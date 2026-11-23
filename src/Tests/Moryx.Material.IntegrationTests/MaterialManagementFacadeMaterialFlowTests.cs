// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moq;
using Moryx.AbstractionLayer.Identity;
using Moryx.AbstractionLayer.Resources;
using Moryx.Material.States;
using NUnit.Framework;

namespace Moryx.Material.IntegrationTests;

[TestFixture]
internal sealed class MaterialManagementFacadeMaterialFlowTests : TestBase
{
    // ToDo: Clean up setup of tests
    [SetUp]
    public override async Task SetUp()
    {
        await base.SetUp();
    }

    [Test]
    public async Task RequestMaterialAsync_WithAvailableContainerType_CreatesContainerInRequestedState()
    {
        // Act
        var requestedContainer = await _materialManagement.RequestMaterialAsync(DummyMaterialRequest, typeof(BasicMaterialContainer));

        // Assert
        var container = _materialManagement.GetContainers().Single();
        var requestedStateInformation = container.StateInformation as RequestedStateInformation;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(container, Is.SameAs(requestedContainer));
            Assert.That(container.Id, Is.GreaterThan(0));
            Assert.That(container.Name, Is.EqualTo($"Request-{DummyMaterialRequest.Id}"));
            Assert.That(container.State, Is.EqualTo(StateClassification.Requested));
            Assert.That(container.Material, Is.EqualTo(DummyMaterialRequest.Material));
            Assert.That(container.Quantity, Is.EqualTo(DummyMaterialRequest.RequestedQuantity));
            Assert.That(container.Unit, Is.EqualTo(DummyMaterialRequest.Unit));
            Assert.That(container.Identity, Is.EqualTo(DummyMaterialRequest.ContainerIdentity));
            Assert.That(requestedStateInformation, Is.Not.Null);
            Assert.That(requestedStateInformation!.RequestId, Is.EqualTo(DummyMaterialRequest.Id));
            Assert.That(requestedStateInformation.ExpectedArrival, Is.EqualTo(DummyMaterialRequest.ExpectedArrival));
            Assert.That(requestedStateInformation.IsPartiallyFulfilled, Is.False);
        }
    }

    [Test]
    public void RequestMaterialAsync_WithAbstractContainerType_ThrowsInvalidOperation()
    {
        Assert.That(async () => await _materialManagement.RequestMaterialAsync(DummyMaterialRequest, typeof(MaterialContainer)),
            Throws.InvalidOperationException, "Should not be able to provide abstract container types for creation");
    }

    [Test]
    public void CancelMaterialRequestAsync_WithPendingRequest_CancelsRequest()
    {
        Assert.Ignore("Test stub for IMaterialManagement.CancelMaterialRequestAsync(Guid, CancellationToken).");
    }

    [Test]
    public void AnnounceMaterialAsync_WithAnnouncement_RecordsInboundMaterial()
    {
        Assert.Ignore("Test stub for IMaterialManagement.AnnounceMaterialAsync(MaterialAnnouncement, CancellationToken).");
    }

    [Test]
    public void DropMaterialAnnouncementAsync_WithAnnouncement_DropsAnnouncement()
    {
        Assert.Ignore("Test stub for IMaterialManagement.DropMaterialAnnouncementAsync(Guid, CancellationToken).");
    }

    [Test]
    public void RegisterContainerAsync_WithContainer_RegistersContainer()
    {
        Assert.Ignore("Test stub for IMaterialManagement.RegisterContainerAsync(IMaterialContainer, CancellationToken).");
    }

    [Test]
    public async Task PreAdviceMaterialAsync_WithExisitingContainer_TransitionsContainerIntoOutboundState()
    {
        // Arrange
        var container = CreateAvailableDummyMaterialContainer(42);
        var preAdvice = new MaterialPreAdvice
        {
            ContainerId = container.Id,
            DepartureReason = PreAdviceReason.Transfer
        };
        _resourceManagementMock.Raise(m => m.ResourceAdded += It.IsAny<EventHandler<IResource>>(), this, container);

        // Act
        _ = await _materialManagement.PreAdviceMaterialAsync(preAdvice);

        // Assert
        var result = _materialManagement.GetContainers().Single();
        var outboundStateInformation = container.StateInformation as OutboundStateInformation;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.SameAs(container));
            Assert.That(result.State, Is.EqualTo(StateClassification.Outbound));
            Assert.That(outboundStateInformation, Is.Not.Null);
            Assert.That(outboundStateInformation!.Reason, Is.EqualTo(preAdvice.DepartureReason));
            Assert.That(outboundStateInformation!.EnteredAt, Is.Not.EqualTo(DateTimeOffset.MinValue));
        }
    }

    [Test]
    public async Task DeregisterContainerAsync_WithExistingContainer_TransitionsContainerIntoDeregisteredState()
    {
        // Arrange
        const long containerId = 42L;
        var container = CreateAvailableDummyMaterialContainer(containerId);
        _resourceManagementMock.Setup(r => r.DeleteAsync(containerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _resourceManagementMock.Raise(m => m.ResourceAdded += It.IsAny<EventHandler<IResource>>(), this, container);
        var expectedFinalQuantity = container.Quantity;

        // Act
        await _materialManagement.DeregisterContainerAsync(containerId);

        // Assert
        var deregisteredStateInformation = container.StateInformation as DeregisteredStateInformation;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(container.State, Is.EqualTo(StateClassification.Deregistered));
            Assert.That(deregisteredStateInformation, Is.Not.Null);
        }
        _resourceManagementMock.Verify(r => r.DeleteAsync(containerId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void DeregisterContainerAsync_WithUnknownContainerId_ThrowsKeyNotFound()
    {
        // Arrange
        const long unknownContainerId = 999L;

        // Act & Assert
        Assert.That(async () => await _materialManagement.DeregisterContainerAsync(unknownContainerId),
            Throws.TypeOf<KeyNotFoundException>(), "Deregistering an unknown container id should throw KeyNotFoundException");
    }

    [Test]
    public async Task DeregisterContainerAsync_WithOutboundContainer_TransitionsToDeregistered()
    {
        // Arrange
        const long containerId = 42L;
        var container = await CreateAvailableDummyMaterialContainerAsync(containerId);
        _resourceManagementMock.Setup(r => r.DeleteAsync(containerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _resourceManagementMock.Raise(m => m.ResourceAdded += It.IsAny<EventHandler<IResource>>(), this, container);
        _ = await _materialManagement.PreAdviceMaterialAsync(new MaterialPreAdvice
        {
            ContainerId = containerId,
            DepartureReason = PreAdviceReason.Transfer
        });

        // Act
        await _materialManagement.DeregisterContainerAsync(containerId);

        // Assert
        Assert.That(container.State, Is.EqualTo(StateClassification.Deregistered));
        _resourceManagementMock.Verify(r => r.DeleteAsync(containerId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
