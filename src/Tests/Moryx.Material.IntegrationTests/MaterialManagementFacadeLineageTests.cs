// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using NUnit.Framework;

namespace Moryx.Material.IntegrationTests;

[TestFixture]
internal sealed class MaterialManagementFacadeLineageTests : TestBase
{
    // ToDo: Clean up setup of tests
    [SetUp]
    public override async Task SetUp()
    {
        await base.SetUp();
    }

    [Test]
    public void RecordLineageAsync_WithLineageEvent_RecordsLineageEvent()
    {
        Assert.Ignore("Test stub for IMaterialManagement.RecordLineageAsync(ILineageEvent, CancellationToken).");
    }

    [Test]
    public void GetLineage_WithContainerId_ReturnsLineageEventsForContainer()
    {
        Assert.Ignore("Test stub for IMaterialManagement.GetLineage(long).");
    }

    [Test]
    public void GetLineage_WithFilter_ReturnsMatchingLineageEvents()
    {
        Assert.Ignore("Test stub for IMaterialManagement.GetLineage(Func<ILineageEvent, bool>).");
    }
}
