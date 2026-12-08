// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using Moryx.Configuration;
using Moryx.Serialization;

namespace Moryx.Material.Management;

/// <summary>
/// Module configuration of the <see cref="ModuleController"/>.
/// </summary>
[DataContract]
public class ModuleConfig : ConfigBase
{
    /// <summary>
    /// Fully-qualified type names (see <see cref="System.Type.FullName"/>) of <see cref="Moryx.Material.IMaterialContainer"/>
    /// implementations that should not appear in the type catalog returned by
    /// <see cref="Facade.IMaterialManagement.GetContainerTypes"/>.
    /// </summary>
    [DataMember, Display(Name = "Excluded Container Types", Description = $"List of {nameof(IMaterialContainer)} types " +
        $"that should not be supported in this application."), PossibleTypes(typeof(IMaterialContainer), UseFullname = true)]
    public List<string> ExcludedContainerTypes { get; set; } = [];
}
