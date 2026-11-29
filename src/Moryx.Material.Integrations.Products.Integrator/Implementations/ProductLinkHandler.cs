// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.AbstractionLayer.Products;
using Moryx.AbstractionLayer.Resources;
using Moryx.Container;
using Moryx.Material.Linking;
using Moryx.Material.Linking.Integration;

namespace Moryx.Material.Integrations.Products.Integrator.Components;

[Component(LifeCycle.Singleton, typeof(IProductLinkHandler))]
internal class ProductLinkHandler(IProductManagement productManagement, IProductLinkingHookFactory hookFactory,
    IProductTypeReferencesPool referencesPool, ModuleConfig Config) :
    LinkHandlerBase<ProductTypeReference, ProductType, ProductLinkingHookConfig>, IProductLinkHandler
{
    protected override IReferencePool<ProductTypeReference> Pool => referencesPool;

    protected override IEnumerable<ProductLinkingHookConfig> HookConfigs => Config.Hooks;

    protected override async Task<ILinkingHook> CreateHookAsync(ProductLinkingHookConfig config, IMaterialContainer container,
        LinkingRequest<ProductTypeReference> request, ValidationContext validationContext, ProductType? target,
        ProductType? previous, CancellationToken cancellationToken)
        => await hookFactory.Create(config, container, request, validationContext, target, previous, cancellationToken);

    protected override void DestroyHook(ILinkingHook hook) => hookFactory.Destroy(hook);

    protected override async Task<(ProductTypeReference Reference, ProductType? BusinessObject)> ResolveAsync(ProductTypeReference target,
        CancellationToken cancellationToken)
    {
        // The pool checks its existing entries first and only queries the facade when necessary
        var reference = await referencesPool.ResolveAsync(target.ProductIdentity, cancellationToken);
        return (reference, reference.ProductType);
    }

    protected override Task<ProductType?> LoadAsync(ProductTypeReference reference, CancellationToken cancellationToken)
        => productManagement.LoadProductFor(reference);
}
