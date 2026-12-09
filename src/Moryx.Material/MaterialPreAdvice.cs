// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.ComponentModel.DataAnnotations;
using Moryx.Material.States;

namespace Moryx.Material;

/// <summary>
/// Announcement that the content of a registered container is ready to leave the system.
/// </summary>
[Display(Name = "Material Pre-Advice", Description = "Announcement that the content of a registered container is ready to leave the system.")]
public class MaterialPreAdvice
{
    /// <summary>
    /// Id of the container being announced for departure.
    /// </summary>
    [Display(Name = "Container ID", Description = "ID of the container being announced for departure.")]
    public long ContainerId { get; set; }

    /// <summary>
    /// Reason for the departure.
    /// </summary>
    [Display(Name = "Departure Reason", Description = "Reason for the container's departure from the system.")]
    public PreAdviceReason DepartureReason { get; set; }
}
