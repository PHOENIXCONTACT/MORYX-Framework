// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.AbstractionLayer.Identity;

namespace Moryx.Material.IntegrationTests.Dummies;

internal sealed class TestIdentifier : IIdentity
{
    public string Identifier { get; set; }

    public bool Equals(IIdentity? other) => other is not null && Identifier == other.Identifier;

    public void SetIdentifier(string identifier) => Identifier = identifier;
}
