// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.ComponentModel;
using Moryx.Container;
using Moryx.Material.States;

namespace Moryx.Material.Management.Components;

[Component(LifeCycle.Singleton, typeof(IFulfillmentMatcher))]
internal sealed class FulfillmentMatcher(IContainerPool containerPool) : IFulfillmentMatcher
{
    public void Start() { }
    public void Stop() { }

    public IMaterialContainer? TryMatch(MaterialAnnouncement announcement)
    {
        var candidates = containerPool.GetAll(c => c.State == StateClassification.Requested);
        // Match by request reference first
        if (!string.IsNullOrEmpty(announcement.RequestReference))
        {
            var match = candidates.FirstOrDefault(c => c.StateInformation is RequestedStateInformation rs &&
                string.Equals(rs.RequestId, announcement.RequestReference, StringComparison.Ordinal));
            if (match != null)
            {
                return match;
            }
        }

        // then by container identity
        if (announcement.ContainerIdentity != null)
        {
            var match = candidates.FirstOrDefault(c =>
                c.Identity != null &&
                string.Equals(c.Identity.Identifier, announcement.ContainerIdentity.Identifier, StringComparison.Ordinal));
            if (match != null)
            {
                return match;
            }
        }

        // then by material
        if (!string.IsNullOrEmpty(announcement.Material))
        {
            return candidates.FirstOrDefault(c =>
                string.Equals(c.Material, announcement.Material, StringComparison.Ordinal) &&
                c.Quantity >= announcement.AnnouncedQuantity);
        }

        return null;
    }

    public IMaterialContainer? TryMatchRegistration(IMaterialContainer container)
    {
        ArgumentNullException.ThrowIfNull(container);

        var candidates = containerPool.GetAll(c => c.State is StateClassification.Requested or StateClassification.Inbound && !ReferenceEquals(c, container));

        // Match by identity first
        if (container.Identity != null)
        {
            var byIdentity = candidates.FirstOrDefault(c =>
                c.Identity != null &&
                string.Equals(c.Identity.Identifier, container.Identity.Identifier, StringComparison.Ordinal));
            if (byIdentity != null)
            {
                return byIdentity;
            }
        }

        // Fallback: match by material + sufficient pending quantity
        if (!string.IsNullOrEmpty(container.Material))
        {
            return candidates.FirstOrDefault(c =>
                string.Equals(c.Material, container.Material, StringComparison.Ordinal) &&
                c.Quantity >= container.Quantity);
        }

        return null;
    }
}
