// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.Container;
using Moryx.Material.Linking;
using Moryx.Material.Linking.Integration;

namespace Moryx.Material.Integrations.Orders.Integrator.Components;

[Component(LifeCycle.Singleton, typeof(IOrderContainerManager))]
internal class OrderContainerManager(IOrderLinkHandler linkHandler, IOrderReferencesPool referencesPool) :
    LinkedContainerManagerBase<OrderReference>, IOrderContainerManager
{
    /// <inheritdoc/>
    protected override ILinkHandler<OrderReference> Handler => linkHandler;

    /// <inheritdoc/>
    protected override IReferencePool<OrderReference> Pool => referencesPool;

    /// <inheritdoc/>
    protected override MaterialContainerLink<OrderReference>? GetLink(IMaterialContainer container)
        => (container as IOrderLinkedMaterialContainer)?.OrderLink;
}
