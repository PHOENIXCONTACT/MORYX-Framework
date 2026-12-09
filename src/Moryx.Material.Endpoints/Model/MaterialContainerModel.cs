// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

namespace Moryx.Material.Endpoints.Model;

public class MaterialContainerModel
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ContainerHostModel? ContainerHost { get; set; }

    public string? Identity { get; set; }

    public string? Material { get; set; }

    public double Quantity { get; set; }

    public string? Unit { get; set; }

    public StateClassificationModel State { get; set; }

    public required MaterialContainerTypeModel Type { get; set; }

    public List<ReferenceModel> References { get; set; } = [];
}
