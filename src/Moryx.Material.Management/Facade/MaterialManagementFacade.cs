// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.AbstractionLayer.Identity;
using Moryx.AbstractionLayer.Resources;
using Moryx.Material.Facade;
using Moryx.Material.Lineage;
using Moryx.Material.Management.Components;
using Moryx.Runtime.Modules;
using Moryx.Tools;

namespace Moryx.Material.Management;

internal sealed class MaterialManagementFacade : FacadeBase, IMaterialManagement
{

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
    public IContainerPool Pool { get; set; }

    public IMaterialFlowHandler MaterialFlowHandler { get; set; }

    public ILineageEventStorage LineageStorage { get; set; }

    public IResourceTypeTreeExtended ResourceTypes { get; set; }

    public ModuleConfig Config { get; set; }

#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

    public override void Activate()
    {
        base.Activate();
        Pool.StateChanged += OnStateChanged;
        Pool.ContainerUpdated += OnContainerUpdated;
        LineageStorage.Recorded += OnLineageRecorded;
    }

    private void OnStateChanged(object? sender, ContainerStateChangedEventArgs e)
        => ContainerStateChanged?.Invoke(this, e);

    private void OnContainerUpdated(object? sender, ContainerUpdatedEventArgs e) => ContainerUpdated?.Invoke(this, e);

    private void OnLineageRecorded(object? sender, ILineageEvent e) =>
        LineageRecorded?.Invoke(this, new LineageRecordedEventArgs((IMaterialContainer)sender, e));

    public override void Deactivate()
    {
        Pool.StateChanged -= OnStateChanged;
        Pool.ContainerUpdated -= OnContainerUpdated;
        LineageStorage.Recorded -= OnLineageRecorded;
        base.Deactivate();
    }

    #region Create

    #endregion

    #region Read

    public IReadOnlyList<Type> GetContainerTypes()
    {
        ValidateHealthState();

        var supportingTypeNodes = ResourceTypes.SupportedTypes(typeof(IMaterialContainer));
        var supportingTypes = new List<Type>();
        supportingTypeNodes.ForEach(tn => ExtractAllSupportedTypes(tn, supportingTypes));

        if (Config.ExcludedContainerTypes.Count > 0)
        {
            supportingTypes.RemoveAll(t => Config.ExcludedContainerTypes.Contains(t.FullName!));
        }

        return supportingTypes;
    }

    public Type GetContainerType(IMaterialContainer container)
    {
        ValidateHealthState();
        return ResourceTypes.GetNode(container).ResourceType;
    }

    private static void ExtractAllSupportedTypes(IResourceTypeNode typeNode, List<Type> supportingTypes)
    {
        // Add non-abstract type
        if (typeNode.Creatable)
        {
            supportingTypes.Add(typeNode.ResourceType);
        }

        // Add derived types which will all also be supported types
        typeNode.DerivedTypes.ForEach(dt => ExtractAllSupportedTypes(dt, supportingTypes));
    }

    public IReadOnlyList<IMaterialContainer> GetContainers()
    {
        ValidateHealthState();
        return Pool.GetAll();
    }

    public IReadOnlyList<IMaterialContainer> GetContainers(Func<IMaterialContainer, bool> filter)
    {
        ValidateHealthState();
        ArgumentNullException.ThrowIfNull(filter, nameof(filter));

        return Pool.GetAll(filter);
    }

    public IMaterialContainer? GetContainer(IIdentity identity)
    {
        ValidateHealthState();
        ArgumentNullException.ThrowIfNull(identity);

        return Pool.GetAll(c => c.Identity != null && identity.Equals(c.Identity)).FirstOrDefault();
    }

    #endregion

    #region Update

    public async Task<IMaterialContainer> RequestMaterialAsync(MaterialRequest request, Type targetContainerType, CancellationToken cancellationToken = default)
    {
        ValidateHealthState();
        ArgumentNullException.ThrowIfNull(request);
        if (!GetContainerTypes().Contains(targetContainerType))
        {
            throw new InvalidOperationException($"{targetContainerType.Name} is not a valid typeNode of material container. " +
                "Check that the necessary packages are known to the assembly and the module configuration for enabled container types.");
        }
        cancellationToken.ThrowIfCancellationRequested();

        return await MaterialFlowHandler.RequestMaterialAsync(request, targetContainerType);
    }

    public Task<IMaterialContainer> AnnounceMaterialAsync(MaterialAnnouncement announcement, CancellationToken cancellationToken = default)
    {
        ValidateHealthState();
        ArgumentNullException.ThrowIfNull(announcement);
        return MaterialFlowHandler.AnnounceMaterialAsync(announcement, cancellationToken);
    }

    public Task RegisterContainerAsync(IMaterialContainer container, CancellationToken cancellationToken = default)
    {
        ValidateHealthState();
        ArgumentNullException.ThrowIfNull(container);
        return MaterialFlowHandler.RegisterContainerAsync(container, cancellationToken);
    }

    public async Task<IMaterialContainer> PreAdviceMaterialAsync(MaterialPreAdvice preAdvice, CancellationToken cancellationToken = default)
    {
        ValidateHealthState();
        ArgumentNullException.ThrowIfNull(preAdvice);
        var container = Pool.Get(preAdvice.ContainerId) ??
            throw new KeyNotFoundException("Material container for pre-advice could not be found.");
        cancellationToken.ThrowIfCancellationRequested();

        return await MaterialFlowHandler.PreAdviceMaterialAsync(container, preAdvice.DepartureReason, cancellationToken);
    }

    public Task CancelMaterialRequestAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        ValidateHealthState();
        return MaterialFlowHandler.CancelMaterialRequestAsync(requestId, cancellationToken);
    }

    public Task DropMaterialAnnouncementAsync(Guid announcementId, CancellationToken cancellationToken = default)
    {
        ValidateHealthState();
        return MaterialFlowHandler.DropMaterialAnnouncementAsync(announcementId, cancellationToken);
    }

    #endregion

    #region Delete

    public async Task DeregisterContainerAsync(long id, CancellationToken cancellationToken = default)
    {
        ValidateHealthState();
        var container = Pool.Get(id) ??
            throw new KeyNotFoundException($"Could not find an {nameof(IMaterialContainer)} with {nameof(IPersistentObject.Id)} '{id}'");

        var finalQuantity = container.Quantity;
        await MaterialFlowHandler.DeregisterContainerAsync(container, cancellationToken);
        //await LineageStorage.RecordAsync(new DeregisterLineageEvent
        //{
        //    ContainerId = id,
        //    FinalQuantity = finalQuantity
        //}, cancellationToken);
    }

    #endregion

    #region Lineage

    public Task RecordLineageAsync(ILineageEvent lineageEvent, CancellationToken cancellationToken = default)
    {
        ValidateHealthState();
        return LineageStorage.RecordAsync(lineageEvent, cancellationToken);
    }

    public IReadOnlyList<ILineageEvent> GetLineage(long containerId)
    {
        ValidateHealthState();
        return LineageStorage.GetForContainer(containerId);
    }

    public IReadOnlyList<ILineageEvent> GetLineage(Func<ILineageEvent, bool> filter)
    {
        ValidateHealthState();
        return LineageStorage.Query(filter);
    }

    #endregion

    #region Events

    public event EventHandler<ContainerStateChangedEventArgs>? ContainerStateChanged;
    public event EventHandler<ContainerUpdatedEventArgs>? ContainerUpdated;
    public event EventHandler<LineageRecordedEventArgs>? LineageRecorded;

    #endregion

}
