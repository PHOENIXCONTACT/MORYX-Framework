// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.Container;
using Moryx.Material.Linking;

namespace Moryx.Material.Integrations.Orders;

/// <summary>
/// Pre-built <see cref="OrderLinkingHook"/> that rejects link requests when the target order or operation
/// cannot be resolved. Configure this hook to enforce strict order-existence validation.
/// </summary>
[Plugin(LifeCycle.Transient, typeof(ILinkingHook), Name = PluginName)]
public class BlockUnknownOrdersHook : OrderLinkingHook
{
    /// <inheritdoc/>
    public const string PluginName = nameof(BlockUnknownOrdersHook);

    /// <inheritdoc />
    public override Task HandleLinkRequestAsync(CancellationToken cancellationToken)
    {
        if (!Request.IsUnlink && Target is null)
        {
            ValidationContext.AddError($"{Request.Target} could not be resolved.", GetType());
        }

        return Task.CompletedTask;
    }
}
