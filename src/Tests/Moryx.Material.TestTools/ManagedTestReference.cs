// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.Material.Linking;

namespace Moryx.Material.TestTools;

/// <summary>
/// Managed variant of <see cref="TestReference"/>, like an integration would substitute it.
/// </summary>
public class ManagedTestReference : TestReference
{
    public ManagedTestReference(string key) : base(key)
    {
        State = ReferenceState.Active;
    }
}
