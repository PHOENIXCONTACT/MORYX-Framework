// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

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
}
