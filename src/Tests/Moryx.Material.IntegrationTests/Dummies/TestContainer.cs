// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.AbstractionLayer.Identity;
using Moryx.Material.States;
using Moryx.Modules;

namespace Moryx.Material.IntegrationTests.Dummies;

internal sealed class TestContainer : MaterialContainer
{
    public new string? Material
    {
        get => base.Material;
        set => base.Material = value;
    }

    public new double Quantity
    {
        get => base.Quantity;
        set => base.Quantity = value;
    }

    /// <summary>
    /// Creates an initialized and started <see cref="TestContainer"/> in <see cref="StateClassification.Uninitialized"/> state.
    /// </summary>
    public static async Task<TestContainer> Create(long id, string? material = null, double quantity = 0, string? unit = null,
        IIdentity? identity = null, StateInformation? stateInformation = null)
    {
        var container = new TestContainer
        {
            Id = id,
            Material = material,
            Quantity = quantity,
            Unit = unit,
            Identity = identity,
            StateInformation = stateInformation
        };

        await ((IAsyncInitializablePlugin)container).InitializeAsync();
        await ((IAsyncInitializablePlugin)container).StartAsync();
        return container;
    }
}
