// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moq;
using Moryx.AbstractionLayer.Resources;
using Moryx.Material.Facade;
using Moryx.Material.IntegrationTests.Dummies;
using Moryx.Material.Management;
using Moryx.Material.States;
using Moryx.TestTools.IntegrationTest;
using NUnit.Framework;

namespace Moryx.Material.IntegrationTests;

[TestFixture]
internal sealed class MaterialManagementConfigTests : TestBase
{
    [SetUp]
    public override Task SetUp()
    {
        // Skip normal setup, we want different configs
        return Task.CompletedTask;
    }

    public override Task TearDown()
    {
        return Task.CompletedTask;
    }

    [Test]
    public async Task GetContainerTypes_WithExcludedType_DoesNotContainExcludedTypeAsync()
    {
        // Arrange
        var config = new ModuleConfig();
        config.Initialize();
        config.ExcludedContainerTypes.Add(typeof(BasicMaterialContainer).FullName!);
        SetupResourceManagementMock();
        SetupResourceTypeTreeMock();
        var env = new MoryxTestEnvironment(typeof(ModuleController), [_resourceManagementMock, _resourceTypeTreeMock], config);
        await env.StartTestModuleAsync();
        var  materialManagement = env.GetTestModule<IMaterialManagement>();

        // Act
        var containerTypes = materialManagement.GetContainerTypes();

        // Assert
        Assert.That(containerTypes, Does.Not.Contain(typeof(BasicMaterialContainer)));
    }
}
