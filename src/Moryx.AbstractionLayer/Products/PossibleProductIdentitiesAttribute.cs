// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.AbstractionLayer.Identity;
using Moryx.Container;
using Moryx.Serialization;

namespace Moryx.AbstractionLayer.Products;

/// <summary>
/// <see cref="PossibleValuesAttribute"/> resolving available product identities from the
/// <see cref="IProductManagement"/> facade.
/// </summary>
public class PossibleProductIdentitiesAttribute : PossibleValuesAttribute
{
    /// <inheritdoc />
    public override bool OverridesConversion => true;

    /// <inheritdoc />
    public override bool UpdateFromPredecessor => false;

    /// <inheritdoc />
    public override IEnumerable<string> GetValues(IContainer localContainer, IServiceProvider serviceProvider)
    {
        if (serviceProvider.GetService(typeof(IProductManagement)) is not IProductManagement facade)
        {
            throw new InvalidOperationException($"Tried to utilize {nameof(PossibleProductIdentitiesAttribute)} without" +
                $" an {nameof(IProductManagement)} facade being available. Make sure a corresponding module is present " +
                $"in your application.");
        }

        try
        {
            var types = facade.LoadTypesAsync(new ProductQuery()).GetAwaiter().GetResult();
            return types.Select(t => t.Identity?.ToString()).Where(s => !string.IsNullOrEmpty(s)).Cast<string>().Distinct().ToArray();
        }
        // TODO: Can HealthStateException be not in Moryx.Runtime?
        catch (Exception e)
        {
            throw new InvalidOperationException($"Tried to utilize {nameof(PossibleProductIdentitiesAttribute)} while" +
                $" the {nameof(IProductManagement)} module was not running. Check the modules state and retry.", e);
        }
    }

    /// <inheritdoc />
    public override object Parse(IContainer container, IServiceProvider serviceProvider, string value)
        => string.IsNullOrEmpty(value) ? NullIdentity.Instance : ProductIdentity.Parse(value);
}
