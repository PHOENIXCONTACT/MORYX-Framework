// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moryx.Logging;
using Moryx.Material.Facade;
using Moryx.Material.Linking;
using Moryx.Material.Linking.Integration;
using Moryx.Material.States;
using Moryx.Material.TestTools;
using Moryx.Modules;

namespace Moryx.Material.Tests;

[TestFixture]
internal sealed class LinkedContainerManagerTests
{
    private readonly List<IMaterialContainer> _containers = [];

    private Mock<IMaterialManagement> _materialManagement = null!;
    private TestLinkHandler _handler = null!;
    private TestReferencePool _pool = null!;
    private TestContainerManager _manager = null!;

    [SetUp]
    public void SetUp()
    {
        _containers.Clear();

        _materialManagement = new Mock<IMaterialManagement>();
        _materialManagement.Setup(m => m.GetContainers(It.IsAny<Func<IMaterialContainer, bool>>()))
            .Returns((Func<IMaterialContainer, bool> filter) => [.. _containers.Where(filter)]);

        _handler = new TestLinkHandler();
        _pool = new TestReferencePool();
        _manager = new TestContainerManager(_handler, _pool)
        {
            Logger = new ModuleLogger("Dummy", new NullLoggerFactory()),
            MaterialManagement = _materialManagement.Object
        };
    }

    [Test]
    public async Task StartAsync_WithContainerWithPendingRequest_ProcessesRequest()
    {
        // Arrange
        var container = await CreateAndAddContainer();
        await container.First.LinkAsync("A");

        // Act
        await _manager.StartAsync(CancellationToken.None);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(container.First.IsAttached, Is.True);
            Assert.That(container.First.HasPendingRequest, Is.False);
            Assert.That(container.First.Reference!.Key, Is.EqualTo("A"));
        }
    }

    [Test]
    public async Task StartAsync_WithLinkedContainer_SubstitutesReferenceWithPooledReference()
    {
        // Arrange
        var container = await CreateAndAddContainer();
        // Link an unmanaged reference, like it is restored from the persisted data
        _handler.Validate = request => Task.FromResult(new LinkingResponse<TestReference>(new ValidationContext(), request.Target));
        await container.First.AttachAsync(container, _handler);
        await container.First.LinkAsync("A");
        container.First.Detach(_handler);

        // Act
        await _manager.StartAsync(CancellationToken.None);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(container.First.Reference, Is.SameAs(_pool.Acquired.Single()));
            Assert.That(container.First.Reference!.Key, Is.EqualTo("A"));
            Assert.That(container.First.IsAttached, Is.True);
        }
    }

    [Test]
    public async Task ContainerStateChanged_OfContainerWithPendingRequest_ProcessesRequest()
    {
        // Arrange
        await _manager.StartAsync(CancellationToken.None);
        var container = await CreateAndAddContainer();
        // Like a resource constructor, the link is requested before the integration knows the container
        var pending = await container.First.LinkAsync("A");

        // Act
        RaiseContainerStateChanged(container, new AvailableStateInformation());

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pending.Status, Is.EqualTo(LinkingStatus.Pending));
            Assert.That(container.First.IsAttached, Is.True);
            Assert.That(container.First.HasPendingRequest, Is.False);
            Assert.That(container.First.Reference, Is.TypeOf<ManagedTestReference>());
            Assert.That(container.First.Reference!.Key, Is.EqualTo("A"));
            Assert.That(_handler.Calls, Is.EqualTo(["validate", "applied"]));
        }
    }

    [Test]
    public async Task ContainerStateChanged_OfContainerWithRejectedPendingRequest_ClearsRequest()
    {
        // Arrange
        await _manager.StartAsync(CancellationToken.None);
        var container = await CreateAndAddContainer();
        await container.First.LinkAsync("A");
        _handler.Validate = _ =>
        {
            var context = new ValidationContext();
            context.AddError("Blocked");
            return Task.FromResult(new LinkingResponse<TestReference>(context));
        };

        // Act
        RaiseContainerStateChanged(container, new AvailableStateInformation());

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(container.First.IsAttached, Is.True);
            Assert.That(container.First.HasPendingRequest, Is.False);
            Assert.That(container.First.Reference, Is.Null);
            Assert.That(_handler.Calls, Is.EqualTo(["validate"]));
        }
    }

    [Test]
    public async Task ContainerStateChanged_ToDeregistered_DetachesAndReleasesReference()
    {
        // Arrange
        await _manager.StartAsync(CancellationToken.None);
        var container = await CreateAndAddContainer();
        RaiseContainerStateChanged(container, new AvailableStateInformation());
        await container.First.LinkAsync("A");
        var linked = container.First.Reference;

        // Act
        RaiseContainerStateChanged(container, new DeregisteredStateInformation());

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(container.First.IsAttached, Is.False);
            Assert.That(_pool.Released, Has.Count.EqualTo(1));
            Assert.That(_pool.Released.Single(), Is.SameAs(linked));
        }
    }

    [Test]
    public async Task StopAsync_WhilePendingRequestIsValidated_WaitsForProcessing()
    {
        // Arrange
        await _manager.StartAsync(CancellationToken.None);
        var container = await CreateAndAddContainer();
        await container.First.LinkAsync("A");

        var gate = new TaskCompletionSource();
        _handler.Validate = async request =>
        {
            await gate.Task;
            return new LinkingResponse<TestReference>(new ValidationContext(), new ManagedTestReference(request.Target!.Key));
        };
        RaiseContainerStateChanged(container, new AvailableStateInformation());

        // Act
        var stopping = _manager.StopAsync(CancellationToken.None);
        var stoppedWhileBlocked = stopping.IsCompleted;
        var pendingWhileBlocked = container.First.HasPendingRequest;
        gate.SetResult();
        await stopping;

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(stoppedWhileBlocked, Is.False, "Stopping must wait for the pending request to be processed.");
            Assert.That(pendingWhileBlocked, Is.True);
            Assert.That(container.First.HasPendingRequest, Is.False);
            Assert.That(container.First.Reference!.Key, Is.EqualTo("A"));
            Assert.That(container.First.IsAttached, Is.False);
        }
    }

    private async Task<LinkedTestContainer> CreateAndAddContainer()
    {
        var container = new LinkedTestContainer
        {
            Id = Random.Shared.Next(1, int.MaxValue),
            Name = "Test Container",
            StateInformation = new AvailableStateInformation(),
        };
        await ((IAsyncInitializablePlugin)container).InitializeAsync();
        _containers.Add(container);
        return container;
    }

    private void RaiseContainerStateChanged(IMaterialContainer container, StateInformation newState)
    {
        _materialManagement.Raise(m => m.ContainerStateChanged += null, new ContainerStateChangedEventArgs(container, null, newState));
    }

    private sealed class TestContainerManager(ILinkHandler<TestReference> handler, IReferencePool<TestReference> pool)
        : LinkedContainerManagerBase<TestReference>
    {
        protected override ILinkHandler<TestReference> Handler => handler;

        protected override IReferencePool<TestReference> Pool => pool;

        protected override MaterialContainerLink<TestReference>? GetLink(IMaterialContainer container)
            => (container as LinkedTestContainer)?.First;
    }

    private sealed class TestReferencePool : IReferencePool<TestReference>
    {
        public List<TestReference> Acquired { get; } = [];

        public List<TestReference?> Released { get; } = [];

        public Task<TestReference> AcquireAsync(TestReference reference, CancellationToken cancellationToken = default)
        {
            var managed = new ManagedTestReference(reference.Key);
            Acquired.Add(managed);
            return Task.FromResult<TestReference>(managed);
        }

        public void Release(TestReference? reference) => Released.Add(reference);
    }
}
