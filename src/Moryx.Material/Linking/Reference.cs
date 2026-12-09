// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using Moryx.Serialization;

namespace Moryx.Material.Linking;

/// <summary>
/// Base class for wrappers around domain object references owned by integrations.
/// </summary>
/// <remarks>
/// References are owned by the integration facade (not the resource). Properties on
/// subclasses are mapped from the underlying business object once it has been resolved.
/// </remarks>
[DataContract]
public abstract class Reference
{
    /// <summary>
    /// Current state of this reference.
    /// </summary>
    [DataMember, EntrySerialize, ReadOnly(true)]
    [Display(Name = "State", Description = "Current lifecycle state of this reference.")]
    public ReferenceState State { get; protected set; } = ReferenceState.Initialized;

    /// <summary>
    /// Checks whether <paramref name="other"/> identifies the same business object as this reference,
    /// independent of the reference instance and its <see cref="State"/>.
    /// </summary>
    public abstract bool Matches(Reference? other);
}

/// <summary>
/// Extension methods for <see cref="Reference"/> and nullable <see cref="Reference"/> instances.
/// </summary>
public static class ReferenceExtensions
{
    extension(Reference reference)
    {
        /// <summary>
        /// Returns <c>true</c> when the reference is in the <see cref="ReferenceState.Active"/> state.
        /// </summary>
        public bool IsActive() => reference.State == ReferenceState.Active;

        /// <summary>
        /// Returns <c>true</c> unless the reference is in the <see cref="ReferenceState.Unavailable"/> state.
        /// </summary>
        public bool IsValid() => reference.State != ReferenceState.Unavailable;
    }

    extension(Reference? reference)
    {
        /// <summary>
        /// Value-based equality check, also handling <c>null</c> on both sides.
        /// </summary>
        public bool ValueEquals(Reference? other) => reference is null ? other is null : reference.Matches(other);
    }
}
