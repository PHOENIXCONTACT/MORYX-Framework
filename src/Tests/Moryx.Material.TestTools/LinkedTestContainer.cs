// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.Runtime.Serialization;

namespace Moryx.Material.TestTools;

[DataContract]
public class LinkedTestContainer : MaterialContainer
{
    [DataMember]
    public TestLink First { get; } = new();

    [DataMember]
    public TestLink Second { get; } = new();

    public LinkedTestContainer()
    {
        RegisterLink(First);
        RegisterLink(Second);
    }
}
