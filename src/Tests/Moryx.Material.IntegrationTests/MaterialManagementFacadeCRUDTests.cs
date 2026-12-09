// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moq;
using Moryx.AbstractionLayer.Resources;
using Moryx.Material.Facade;
using Moryx.Material.IntegrationTests.Dummies;
using Moryx.Material.States;
using NUnit.Framework;

namespace Moryx.Material.IntegrationTests;

[TestFixture]
internal sealed class MaterialManagementFacadeCRUDTests : TestBase
{
    [Test]
    public void GetContainerTypes_InTestEnvironment_ReturnsOnlyTheBaseClass()
    {
        // Act
        var containerTypes = _materialManagement.GetContainerTypes();

        // Assert
        Assert.That(containerTypes, Is.EquivalentTo([typeof(BasicMaterialContainer)]));
    }

    [Test]
    public async Task GetContainerType_WithKnownContainer_ReturnsContainerTypeAsync()
    {
        // Arrange
        var container = await TestContainer.Create(1);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, container);
        var typeNode = new ResourceTypeNodeMock(nameof(TestContainer), typeof(TestContainer), true);
        _resourceTypeTreeMock.Setup(t => t.GetNode(It.IsAny<IResource>())).Returns(typeNode);

        // Act
        var type = _materialManagement.GetContainerType(container);

        // Assert
        Assert.That(type, Is.EqualTo(typeof(TestContainer)));
    }

    [Test]
    public async Task GetContainers_WithoutFilter_ReturnsAllContainersAsync()
    {
        // Arrange
        var container1 = await TestContainer.Create(1, DummyMaterialRequest.Material);
        var container2 = await TestContainer.Create(2, DummyMaterialRequest.Material);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, container1);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, container2);

        // Act
        var containers = _materialManagement.GetContainers();

        // Assert
        Assert.That(containers, Is.EquivalentTo([container1, container2]));
    }

    [Test]
    public async Task GetContainers_WithFilter_ReturnsMatchingContainersAsync()
    {
        // Arrange
        const string targetMaterial = "Target Material";
        var matchingContainer = await TestContainer.Create(1, targetMaterial);
        var otherContainer = await TestContainer.Create(2, "Other Material");
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, matchingContainer);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, otherContainer);

        // Act
        var containers = _materialManagement.GetContainers(c => c.Material == targetMaterial);

        // Assert
        Assert.That(containers, Is.EquivalentTo([matchingContainer]));
    }

    [Test]
    public async Task GetContainer_WithIdentity_ReturnsMatchingContainerAsync()
    {
        // Arrange
        var targetIdentity = new TestIdentifier { Identifier = "Target Container" };
        var matchingContainer = await TestContainer.Create(1, identity: targetIdentity);
        var otherContainer = await TestContainer.Create(2);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, matchingContainer);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, otherContainer);

        // Act
        var result = _materialManagement.GetContainer(targetIdentity);

        // Assert
        Assert.That(result, Is.SameAs(matchingContainer));
    }

    [Test]
    public void ResourceAdded_WithNonMaterialContainer_IsIgnoredByPool()
    {
        // Arrange
        var nonContainer = new Mock<IResource>().Object;

        // Act
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, nonContainer);

        // Assert
        Assert.That(_materialManagement.GetContainers(), Is.Empty);
    }

    [Test]
    public async Task ResourceRemoved_WithAvailableContainer_RaisesStateChangedWithFinalDeregistrationAsync()
    {
        // Arrange
        var container = await CreateAvailableDummyMaterialContainerAsync(42L);
        _resourceManagementMock.Raise(m => m.ResourceAdded += null, _resourceManagementMock.Object, container);

        ContainerStateChangedEventArgs? captured = null;
        _materialManagement.ContainerStateChanged += (_, args) => captured = args;

        // Act
        _resourceManagementMock.Raise(m => m.ResourceRemoved += null, _resourceManagementMock.Object, container);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured!.NewStateInformation, Is.InstanceOf<DeregisteredStateInformation>());
        }
    }
}
