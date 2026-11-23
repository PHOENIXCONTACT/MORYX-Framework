// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

namespace Moryx.Material.Endpoints.Model;

public class ContainerHostModel
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? TypeName { get; set; }

    public string? TypeDescription { get; set; }
}
