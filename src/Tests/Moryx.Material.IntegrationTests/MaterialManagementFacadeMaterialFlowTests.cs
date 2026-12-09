// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moq;
using Moryx.AbstractionLayer.Resources;
using Moryx.Material.IntegrationTests.Dummies;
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
        // Arrange
        var request = DummyMaterialRequest;

        // Act
        var requestedContainer = await _materialManagement.RequestMaterialAsync(request, typeof(BasicMaterialContainer));

        // Assert
        var container = _materialManagement.GetContainers().Single();
        var requestedStateInformation = container.StateInformation as RequestedStateInformation;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(container, Is.SameAs(requestedContainer));
            Assert.That(container.Id, Is.GreaterThan(0));
            Assert.That(container.Name, Is.EqualTo($"Request-{request.Id}"));
            Assert.That(container.State, Is.EqualTo(StateClassification.Requested));
            Assert.That(container.Material, Is.EqualTo(request.Material));
            Assert.That(container.Quantity, Is.EqualTo(request.RequestedQuantity));
            Assert.That(container.Unit, Is.EqualTo(request.Unit));
            Assert.That(container.Identity, Is.EqualTo(request.ContainerIdentity));
            Assert.That(requestedStateInformation, Is.Not.Null);
            Assert.That(requestedStateInformation!.RequestId, Is.EqualTo(request.Id));
            Assert.That(requestedStateInformation.ExpectedArrival, Is.EqualTo(request.ExpectedArrival));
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
    public async Task CancelMaterialRequestAsync_WithPendingRequest_CancelsRequest()
    {
        // Arrange
        var request = DummyMaterialRequest;
        _resourceManagementMock.Setup(r => r.DeleteAsync(42L, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var container = await _materialManagement.RequestMaterialAsync(request, typeof(BasicMaterialContainer));

        // Act
        await _materialManagement.CancelMaterialRequestAsync(Guid.Parse(request.Id));

        // Assert
        Assert.That(container.State, Is.EqualTo(StateClassification.Deregistered));
        _resourceManagementMock.Verify(r => r.DeleteAsync(42L, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task AnnounceMaterialAsync_WithAnnouncement_RecordsInboundMaterial()
    {
        // Arrange
        var announcement = DummyMaterialAnnouncement;

        // Act
        var result = await _materialManagement.AnnounceMaterialAsync(announcement);

        // Assert
        var inboundInfo = result.StateInformation as InboundStateInformation;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.State, Is.EqualTo(StateClassification.Inbound));
            Assert.That(inboundInfo, Is.Not.Null);
            Assert.That(inboundInfo!.AnnouncementId, Is.EqualTo(announcement.Id));
        }
    }

    [Test]
    public async Task AnnounceMaterialAsync_WithMatchingRequest_TransitionsRequestedContainerToInbound()
    {
        // Arrange
        var requestId = DummyMaterialRequest.Id;
        var requestedContainer = await _materialManagement.RequestMaterialAsync(DummyMaterialRequest, typeof(BasicMaterialContainer));
        var announcement = DummyMaterialAnnouncement;
        announcement.RequestReference = requestId;

        // Act
        var result = await _materialManagement.AnnounceMaterialAsync(announcement);

        // Assert
        var inboundInfo = result.StateInformation as InboundStateInformation;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.SameAs(requestedContainer));
            Assert.That(result.State, Is.EqualTo(StateClassification.Inbound));
            Assert.That(inboundInfo, Is.Not.Null);
            Assert.That(inboundInfo!.RequestReference, Is.EqualTo(requestId));
        }
    }

    [Test]
    public async Task AnnounceMaterialAsync_WithMatchingContainerIdentity_TransitionsRequestedContainerToInbound()
    {
        // Arrange
        var requestedContainer = await _materialManagement.RequestMaterialAsync(DummyMaterialRequest, typeof(BasicMaterialContainer));
        var announcement = DummyMaterialAnnouncement;
        announcement.ContainerIdentity = requestedContainer.Identity;

        // Act
        var result = await _materialManagement.AnnounceMaterialAsync(announcement);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.SameAs(requestedContainer));
            Assert.That(result.State, Is.EqualTo(StateClassification.Inbound));
        }
    }

    [Test]
    public async Task AnnounceMaterialAsync_WithMatchingMaterial_TransitionsRequestedContainerToInbound()
    {
        // Arrange
        var requestedContainer = await _materialManagement.RequestMaterialAsync(DummyMaterialRequest, typeof(BasicMaterialContainer));

        // Act
        var result = await _materialManagement.AnnounceMaterialAsync(DummyMaterialAnnouncement);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.SameAs(requestedContainer));
            Assert.That(result.State, Is.EqualTo(StateClassification.Inbound));
        }
    }

    [Test]
    public async Task DropMaterialAnnouncementAsync_WithAnnouncement_DropsAnnouncement()
    {
        // Arrange
        _resourceManagementMock.Setup(r => r.DeleteAsync(42L, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var announcement = DummyMaterialAnnouncement;
        var container = await _materialManagement.AnnounceMaterialAsync(announcement);
        var announcementId = Guid.Parse(announcement.Id);

        // Act
        await _materialManagement.DropMaterialAnnouncementAsync(announcementId);

        // Assert
        Assert.That(container.State, Is.EqualTo(StateClassification.Deregistered));
        _resourceManagementMock.Verify(r => r.DeleteAsync(42L, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task RegisterContainerAsync_WithContainer_RegistersContainer()
    {
        // Arrange
        const long physicalId = 43L;
        var physical = await TestContainer.Create(physicalId, DummyMaterialRequest.Material, DummyMaterialRequest.RequestedQuantity, DummyMaterialRequest.Unit);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, physical);

        // Act
        await _materialManagement.RegisterContainerAsync(physical);

        // Assert
        Assert.That(physical.State, Is.EqualTo(StateClassification.Available));
    }

    [Test]
    public async Task RegisterContainerAsync_WithMatchingVirtualContainer_DeletesVirtualAndRegistersPhysical()
    {
        // Arrange
        var request = DummyMaterialRequest;
        _resourceManagementMock.Setup(r => r.DeleteAsync(42L, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var virtualContainer = await _materialManagement.RequestMaterialAsync(request, typeof(BasicMaterialContainer));

        const long physicalId = 43L;
        var physical = await TestContainer.Create(physicalId, DummyMaterialRequest.Material, DummyMaterialRequest.RequestedQuantity, DummyMaterialRequest.Unit);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, physical);

        // Act
        await _materialManagement.RegisterContainerAsync(physical);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(physical.State, Is.EqualTo(StateClassification.Available));
            Assert.That(virtualContainer.State, Is.EqualTo(StateClassification.Deregistered));
        }
        _resourceManagementMock.Verify(r => r.DeleteAsync(42L, It.IsAny<CancellationToken>()), Times.Once);
    }
    [Test]
    public async Task RegisterContainerAsync_WithMatchingContainerIdentity_UpdatesVirtualAndRegistersPhysical()
    {
        // Arrange
        var request = DummyMaterialRequest;
        _resourceManagementMock.Setup(r => r.DeleteAsync(42L, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var virtualContainer = await _materialManagement.RequestMaterialAsync(request, typeof(BasicMaterialContainer));

        const long physicalId = 43L;
        var physical = await TestContainer.Create(physicalId, DummyMaterialRequest.Material,
            DummyMaterialRequest.RequestedQuantity, DummyMaterialRequest.Unit, identity: DummyIdentifier);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, physical);

        // Act
        await _materialManagement.RegisterContainerAsync(physical);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(physical.State, Is.EqualTo(StateClassification.Available));
            Assert.That(virtualContainer.State, Is.EqualTo(StateClassification.Deregistered));
        }
        _resourceManagementMock.Verify(r => r.DeleteAsync(42L, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task RegisterContainerAsync_WithPartiallyMatchingVirtualContainer_ReducesVirtualQuantityAndRegistersPhysical()
    {
        // Arrange
        var request = DummyMaterialRequest;
        var virtualContainer = await _materialManagement.RequestMaterialAsync(request, typeof(BasicMaterialContainer));

        const long physicalId = 43L;
        var partialQuantity = DummyMaterialRequest.RequestedQuantity / 2;
        var physical = await TestContainer.Create(physicalId, DummyMaterialRequest.Material, partialQuantity, DummyMaterialRequest.Unit);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, physical);

        // Act
        await _materialManagement.RegisterContainerAsync(physical);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(physical.State, Is.EqualTo(StateClassification.Available));
            Assert.That(virtualContainer.State, Is.EqualTo(StateClassification.Requested));
            Assert.That(virtualContainer.Quantity, Is.EqualTo(DummyMaterialRequest.RequestedQuantity - partialQuantity));
        }
    }

    [Test]
    public async Task PreAdviceMaterialAsync_WithExisitingContainer_TransitionsContainerIntoOutboundState()
    {
        // Arrange
        var container = await CreateAvailableDummyMaterialContainerAsync(42);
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
        var container = await CreateAvailableDummyMaterialContainerAsync(containerId);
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
