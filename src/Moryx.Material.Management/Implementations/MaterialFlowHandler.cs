// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Microsoft.Extensions.Logging;
using Moryx.AbstractionLayer.Resources;
using Moryx.Container;
using Moryx.Logging;
using Moryx.Material.States;

namespace Moryx.Material.Management.Components;

[Component(LifeCycle.Singleton, typeof(IMaterialFlowHandler))]
internal sealed class MaterialFlowHandler(IResourceManagement resourceManagement, IContainerPool pool,
    IFulfillmentMatcher matcher, IModuleLogger logger) : IMaterialFlowHandler, ILoggingComponent
{
    public IModuleLogger Logger { get; set; } = logger;

    #region Lifecycle

    public void Start() { }
    public void Stop() { }

    #endregion

    #region IMaterialFlowHandler
    public async Task<IMaterialContainer> RequestMaterialAsync(MaterialRequest request, Type targetContainerType)
    {
        request.Id ??= Guid.NewGuid().ToString();

        // Create a virtual container resource
        var containerId = await resourceManagement.CreateUnsafeAsync(targetContainerType, resource =>
        {
            resource.Name = $"Request-{request.Id}";
            resource.Description = "Generated, virtual material container for requested material";

            var container = (IMaterialContainer)resource;
            container.Identity = request.ContainerIdentity;
            container.UpdateMaterial(new MaterialUpdate
            {
                Kind = UpdateKind.MaterialType | UpdateKind.FillingLevel,
                Material = request.Material,
                Quantity = request.RequestedQuantity,
                Unit = request.Unit
            });
            return Task.CompletedTask;
        }, CancellationToken.None);

        var created = pool.Get(containerId)
            ?? throw new InvalidOperationException($"Created container {containerId} not found in pool");

        var requestedState = new RequestedStateInformation
        {
            RequestId = request.Id,
            ExpectedArrival = request.ExpectedArrival
        };

        created.TransitionTo(requestedState);

        return created;
    }

    public async Task CancelMaterialRequestAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        var match = pool.GetAll(c => c.StateInformation is RequestedStateInformation rs &&
            string.Equals(rs.RequestId, requestId.ToString(), StringComparison.Ordinal)).FirstOrDefault();
        if (match == null)
        {
            throw new ArgumentException($"No pending request with id {requestId}.", nameof(requestId));
        }

        match.TransitionTo(new DeregisteredStateInformation());
        if (!await resourceManagement.DeleteAsync(match.Id, cancellationToken))
        {
            Logger.LogWarning("Requested container {id}-{name} transitioned to deregistered on cancellation, but could not be deleted from {resources}",
                match.Id, match.Name, nameof(IResourceManagement));
        }
    }

    public async Task<IMaterialContainer> AnnounceMaterialAsync(MaterialAnnouncement announcement, CancellationToken cancellationToken = default)
    {
        var existing = matcher.TryMatch(announcement);
        if (existing != null)
        {
            if (existing.StateInformation is RequestedStateInformation rs)
            {
                rs.IsPartiallyFulfilled = true;
            }

            if (announcement.ContainerIdentity != null)
            {
                existing.Identity = announcement.ContainerIdentity;
            }

            existing.TransitionTo(new InboundStateInformation
            {
                AnnouncementId = announcement.Id,
                ExpectedArrival = announcement.ExpectedArrival,
                RequestReference = announcement.RequestReference
            });
            return existing;
        }

        // TODO: Do we need to make this type providabel via the API?
        var containerId = await resourceManagement.CreateUnsafeAsync(typeof(BasicMaterialContainer), resource =>
        {
            var container = (MaterialContainer)resource;
            container.Name = $"Announcement-{announcement.Id}";
            container.Identity = announcement.ContainerIdentity;
            container.Unit = announcement.Unit;
            container.UpdateMaterial(new MaterialUpdate
            {
                Kind = UpdateKind.MaterialType | UpdateKind.FillingLevel,
                Material = announcement.Material,
                Quantity = announcement.AnnouncedQuantity,
                Unit = announcement.Unit
            });
            return Task.CompletedTask;
        }, cancellationToken);

        var created = pool.Get(containerId)
            ?? throw new InvalidOperationException($"Created container {containerId} not found in pool");

        created.TransitionTo(new InboundStateInformation
        {
            AnnouncementId = announcement.Id,
            ExpectedArrival = announcement.ExpectedArrival,
            RequestReference = announcement.RequestReference
        });
        return created;
    }

    public async Task DropMaterialAnnouncementAsync(Guid announcementId, CancellationToken cancellationToken = default)
    {
        var match = pool.GetAll(c => c.StateInformation is InboundStateInformation ins &&
            string.Equals(ins.AnnouncementId, announcementId.ToString(), StringComparison.Ordinal)).FirstOrDefault();
        if (match == null)
        {
            throw new ArgumentException($"No active announcement with id {announcementId}.", nameof(announcementId));
        }

        match.TransitionTo(new DeregisteredStateInformation());
        if (!await resourceManagement.DeleteAsync(match.Id, cancellationToken))
        {
            Logger.LogWarning("Inbound container {id}-{name} transitioned to deregistered on announcement drop, but could not be deleted from {resources}",
                match.Id, match.Name, nameof(IResourceManagement));
        }
    }

    public async Task RegisterContainerAsync(IMaterialContainer container, CancellationToken cancellationToken = default)
    {
        var match = matcher.TryMatchRegistration(container);
        if (match != null)
        {
            if (container.Identity != null)
            {
                match.Identity = container.Identity;
            }

            match.UpdateMaterial(new MaterialUpdate
            {
                Kind = UpdateKind.FillingLevel | UpdateKind.Relative,
                Quantity = container.Quantity
            });

            if (match.Quantity <= 0)
            {
                match.TransitionTo(new DeregisteredStateInformation());
                if (!await resourceManagement.DeleteAsync(match.Id, cancellationToken))
                {
                    Logger.LogWarning("Virtual container {id}-{name} was deregistered on physical registration, but could not be deleted from {resources}",
                        match.Id, match.Name, nameof(IResourceManagement));
                }
            }
        }

        container.TransitionTo(new AvailableStateInformation());
    }

    public Task<IMaterialContainer> PreAdviceMaterialAsync(IMaterialContainer container, PreAdviceReason departureReason, CancellationToken cancellationToken)
    {
        var outbound = new OutboundStateInformation { Reason = departureReason };
        cancellationToken.ThrowIfCancellationRequested();
        container.TransitionTo(outbound);
        return Task.FromResult(container);
    }

    public async Task DeregisterContainerAsync(IMaterialContainer container, CancellationToken cancellationToken = default)
    {
        var deregistration = new DeregisteredStateInformation();
        cancellationToken.ThrowIfCancellationRequested();
        container.TransitionTo(deregistration);
        var isDeleted = await resourceManagement.DeleteAsync(container.Id, CancellationToken.None);
        if (!isDeleted)
        {
            Logger.LogWarning("Material container {id}-{name} was deregisted, but failed to be deleted from the underlying {resources}",
                container.Id, container.Name, nameof(IResourceManagement));
        }
    }

    public event EventHandler<StateChangedEventArgs>? StateChanged;

    #endregion
}
