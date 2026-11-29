// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moq;
using Moryx.AbstractionLayer.Identity;
using Moryx.AbstractionLayer.Resources;
using Moryx.Material.States;
using NUnit.Framework;

namespace Moryx.Material.IntegrationTests;

[TestFixture]
internal sealed class MaterialManagementFacadeCRUDTests : TestBase
{
    // ToDo: Clean up setup of tests
    [SetUp]
    public override async Task SetUp()
    {
        await base.SetUp();
    }

    [Test]
    public void GetContainerTypes_InTestEnvironment_ReturnsOnlyTheBaseClass()
    {
        // Act
        var containerTypes = _materialManagement.GetContainerTypes();

        // Assert
        Assert.That(containerTypes, Is.EquivalentTo([typeof(BasicMaterialContainer)]));
    }

    [Test]
    public void GetContainers_WithoutFilter_ReturnsAllContainers()
    {
        Assert.Ignore("Test stub for IMaterialManagement.GetContainers().");
    }

    [Test]
    public void GetContainers_WithFilter_ReturnsMatchingContainers()
    {
        Assert.Ignore("Test stub for IMaterialManagement.GetContainers(Func<IMaterialContainer, bool>).");
    }

    [Test]
    public void GetContainer_WithIdentity_ReturnsMatchingContainer()
    {
        Assert.Ignore("Test stub for IMaterialManagement.GetContainer(IIdentity).");
    }
}
