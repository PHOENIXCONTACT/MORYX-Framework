// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.Logging;
using Moryx.Material.Facade;
using Moryx.Modules;

namespace Moryx.Material.Management.Components;

/// <summary>
/// Internal pool of <see cref="IMaterialContainer"/> instances tracked by the module.
/// </summary>
internal interface IContainerPool : IAsyncPlugin, ILoggingComponent
{
    IReadOnlyList<IMaterialContainer> GetAll();

    IReadOnlyList<IMaterialContainer> GetAll(Func<IMaterialContainer, bool> filter);

    IMaterialContainer? Get(long id);

    event EventHandler<ContainerUpdatedEventArgs>? ContainerUpdated;

    event EventHandler<ContainerStateChangedEventArgs>? StateChanged;
}
