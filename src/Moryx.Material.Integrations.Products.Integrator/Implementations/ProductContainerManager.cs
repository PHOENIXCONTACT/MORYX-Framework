// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.Container;
using Moryx.Material.Linking;
using Moryx.Material.Linking.Integration;

namespace Moryx.Material.Integrations.Products.Integrator.Components;

[Component(LifeCycle.Singleton, typeof(IProductContainerManager))]
internal class ProductContainerManager(IProductLinkHandler linkHandler, IProductTypeReferencesPool referencesPool) :
    LinkedContainerManagerBase<ProductTypeReference>, IProductContainerManager
{
    protected override ILinkHandler<ProductTypeReference> Handler => linkHandler;

    protected override IReferencePool<ProductTypeReference> Pool => referencesPool;

    protected override MaterialContainerLink<ProductTypeReference>? GetLink(IMaterialContainer container)
        => (container as IProductLinkedMaterialContainer)?.ProductLink;
}
