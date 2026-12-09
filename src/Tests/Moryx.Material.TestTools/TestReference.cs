// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.Runtime.Serialization;
using Moryx.Material.Linking;

namespace Moryx.Material.TestTools;

/// <summary>
/// Reference to a business object identified by a key.
/// </summary>
[DataContract]
public class TestReference(string key) : Reference
{
    [DataMember]
    public string Key { get; protected set; } = key;

    public override bool Matches(Reference? other) => other is TestReference test && test.Key == Key;

    public override string ToString() => $"Test '{Key}'";
}
