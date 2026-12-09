// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.Container;
using Moryx.Material.Linking;
using Moryx.Material.Linking.Integration;
using Moryx.Orders;

namespace Moryx.Material.Integrations.Orders.Integrator.Components;

[Component(LifeCycle.Singleton, typeof(IOrderLinkHandler))]
internal class OrderLinkHandler(IOrderManagement orderManagement, IOrderLinkingHookFactory hookFactory,
    IOrderReferencesPool referencesPool, ModuleConfig config) :
    LinkHandlerBase<OrderReference, Order, OrderLinkingHookConfig>, IOrderLinkHandler
{
    /// <inheritdoc/>
    protected override IReferencePool<OrderReference> Pool => referencesPool;

    /// <inheritdoc/>
    protected override IEnumerable<OrderLinkingHookConfig> HookConfigs => config.Hooks;

    /// <inheritdoc/>
    protected override async Task<ILinkingHook> CreateHookAsync(OrderLinkingHookConfig config, IMaterialContainer container,
        LinkingRequest<OrderReference> request, ValidationContext validationContext, Order? target, Order? previous,
        CancellationToken cancellationToken)
        => await hookFactory.Create(config, container, request, validationContext, target, previous, cancellationToken);

    /// <inheritdoc/>
    protected override void DestroyHook(ILinkingHook hook) => hookFactory.Destroy(hook);

    /// <inheritdoc/>
    protected override async Task<(OrderReference Reference, Order? BusinessObject)> ResolveAsync(OrderReference target,
        CancellationToken cancellationToken)
    {
        var order = await LoadAsync(target, cancellationToken);
        var managedReference = await referencesPool.AcquireAsync(target, cancellationToken);
        return (managedReference, order);
    }

    /// <inheritdoc/>
    protected override Task<Order?> LoadAsync(OrderReference reference, CancellationToken cancellationToken)
        => orderManagement.LoadOrderFor(reference);
}
