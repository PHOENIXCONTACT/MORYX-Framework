// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.Runtime.Serialization;
using Moryx.Material.Linking;

namespace Moryx.Material.TestTools;

[DataContract]
public sealed class TestLink : MaterialContainerLink<TestReference>
{
    public Task<LinkingResult> LinkAsync(string key, CancellationToken cancellationToken = default)
        => RequestAsync(new TestReference(key), cancellationToken);
}
