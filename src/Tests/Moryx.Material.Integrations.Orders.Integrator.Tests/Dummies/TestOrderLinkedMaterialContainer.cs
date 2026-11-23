// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.Runtime.Serialization;
using Moryx.Material.States;
using Moryx.Modules;
using Moryx.Serialization;
using Newtonsoft.Json;

namespace Moryx.Material.Integrations.Orders.Integrator.Tests;

internal sealed class TestOrderLinkedMaterialContainer : MaterialContainer, IOrderLinkedMaterialContainer
{
    /// <inheritdoc />
    [DataMember]
    public OrderLink OrderLink { get; } = new();

    public TestOrderLinkedMaterialContainer()
    {
        RegisterLink(OrderLink);
    }

    /// <summary>
    /// Creates an initialized and started <see cref="TestOrderLinkedMaterialContainer"/> in <see cref="StateClassification.Available"/> state.
    /// </summary>
    public static async Task<TestOrderLinkedMaterialContainer> Create(OrderReference? reference = null)
    {
        var container = new TestOrderLinkedMaterialContainer
        {
            Id = Random.Shared.Next(1, int.MaxValue),
            Name = "Test Container",
            StateInformation = new AvailableStateInformation(),
        };

        if (reference is not null)
        {
            // Restore the link like the resource management does when loading a persisted container, we intentionally don't have a setter here
            var extensionData = JsonConvert.SerializeObject(new { OrderLink = new { Reference = reference } }, JsonSettings.Minimal);
            JsonConvert.PopulateObject(extensionData, container, JsonSettings.Minimal);
        }
        await ((IAsyncInitializablePlugin)container).InitializeAsync();
        await ((IAsyncInitializablePlugin)container).StartAsync();
        return container;
    }
}
