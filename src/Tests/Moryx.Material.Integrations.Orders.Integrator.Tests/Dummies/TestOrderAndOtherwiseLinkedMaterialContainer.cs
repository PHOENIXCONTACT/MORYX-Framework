// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.Runtime.Serialization;
using Moryx.Material.TestTools;

namespace Moryx.Material.Integrations.Orders.Integrator.Tests;

[DataContract]
internal sealed class TestOrderAndOtherwiseLinkedMaterialContainer : MaterialContainer,
    IOrderLinkedMaterialContainer
{
    [DataMember]
    public OrderLink OrderLink { get; } = new();

    [DataMember]
    public TestLink OtherLink { get; } = new();

    public TestOrderAndOtherwiseLinkedMaterialContainer()
    {
        RegisterLink(OrderLink);
        RegisterLink(OtherLink);
    }
}
