// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.Material.Linking;

namespace Moryx.Material.Tests;

[TestFixture]
internal sealed class ReferenceExtensionsTests
{
    private sealed class StubReference : Reference
    {
        public StubReference(ReferenceState state) => State = state;

        public override bool Matches(Reference? other) => ReferenceEquals(this, other);
    }

    [TestCase(ReferenceState.Active, true)]
    [TestCase(ReferenceState.Initialized, false)]
    [TestCase(ReferenceState.Inactive, false)]
    [TestCase(ReferenceState.Unavailable, false)]
    public void IsActive_ReturnsExpectedResult(ReferenceState state, bool expected)
    {
        Assert.That(new StubReference(state).IsActive(), Is.EqualTo(expected));
    }

    [TestCase(ReferenceState.Unavailable, false)]
    [TestCase(ReferenceState.Initialized, true)]
    [TestCase(ReferenceState.Active, true)]
    [TestCase(ReferenceState.Inactive, true)]
    public void IsValid_ReturnsExpectedResult(ReferenceState state, bool expected)
    {
        Assert.That(new StubReference(state).IsValid(), Is.EqualTo(expected));
    }
}
