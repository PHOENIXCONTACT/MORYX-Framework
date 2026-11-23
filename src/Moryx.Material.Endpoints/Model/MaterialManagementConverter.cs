// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.AbstractionLayer.Resources;
using Moryx.Factory;
using Moryx.Material.Facade;
using Moryx.Material.Integrations.Orders;
using Moryx.Material.States;
using Moryx.Tools;

namespace Moryx.Material.Endpoints.Model;

internal static class MaterialManagementConverter
{
    #region ToModel
    public static MaterialContainerTypeModel ToModel(this Type type) => new()
    {
        FullName = type.FullName ?? "",
        DisplayName = type.GetDisplayName(),
        Description = type.GetDescription(),
        Icon = type.GetCustomAttribute<EntryVisualizationAttribute>(true)?.Icon ?? ""
    };

    public static ContainerHostModel? ToModel(this IResource? resource)
    {
        if (resource is null)
        {
            return null;
        }

        var type = resource.GetType();
        return new ContainerHostModel
        {
            Id = resource.Id,
            Name = resource.Name,
            TypeName = type.GetDisplayName(),
            TypeDescription = type.GetDescription()
        };
    }

    public static StateClassificationModel ToModel(this StateClassification state) => state switch
    {
        StateClassification.Uninitialized => StateClassificationModel.Uninitialized,
        StateClassification.Requested => StateClassificationModel.Requested,
        StateClassification.Inbound => StateClassificationModel.Inbound,
        StateClassification.Available => StateClassificationModel.Available,
        StateClassification.Outbound => StateClassificationModel.Outbound,
        StateClassification.Deregistered => StateClassificationModel.Deregistered,
        _ => StateClassificationModel.Uninitialized
    };

    public static IReadOnlyList<StateClassificationDescriptorModel> ToModels(this IEnumerable<StateClassificationModel> classifications)
        => classifications.Select(c => c.ToModel()).ToArray();

    public static StateClassificationDescriptorModel ToModel(this StateClassificationModel classification) => new()
    {
        State = classification,
        StateDisplayName = classification.GetDisplayName(),
        StateDescription = classification.GetDescription()
    };

    public static PreAdviceDepartureReasonModel ToModel(this PreAdviceDepartureReason reason) => reason switch
    {
        PreAdviceDepartureReason.FinishedGoods => PreAdviceDepartureReasonModel.FinishedGoods,
        PreAdviceDepartureReason.UnusedMaterial => PreAdviceDepartureReasonModel.UnusedMaterial,
        PreAdviceDepartureReason.Transfer => PreAdviceDepartureReasonModel.Transfer,
        PreAdviceDepartureReason.Scrap => PreAdviceDepartureReasonModel.Scrap,
        PreAdviceDepartureReason.Other => PreAdviceDepartureReasonModel.Other,
        _ => PreAdviceDepartureReasonModel.Other
    };

    public static IReadOnlyList<MaterialContainerModel> ToModels(this IEnumerable<IMaterialContainer> containers,
        IMaterialManagement withTypeProvider) => containers.Select(c => c.ToModel(withTypeProvider)).ToArray();

    public static MaterialContainerModel ToModel(this IMaterialContainer container, IMaterialManagement typeProvider)
    {
        var containerModel = new MaterialContainerModel
        {
            Id = container.Id,
            Name = container.Name,
            ContainerHost = container.ContainerHost.ToModel(),
            Identity = container.Identity?.Identifier,
            Material = container.Material,
            Quantity = container.Quantity,
            Unit = container.Unit,
            State = container.State.ToModel(),
            Type = typeProvider.GetContainerType(container).ToModel(),
        };

        foreach (var reference in container.Links.Select(l => l.CurrentReference))
        {
            if (reference is OrderReference orderReference)
            {
                containerModel.References.Add(orderReference.ToModel());
            }
        }

        return containerModel;
    }

    public static PreAdviceModel ToModel(this MaterialPreAdvice preAdvice) => new()
    {
        ContainerId = preAdvice.ContainerId,
        DepartureReason = preAdvice.DepartureReason.ToModel()
    };
    #endregion

    #region ToBusiness
    public static PreAdviceDepartureReason ToBusiness(this PreAdviceDepartureReasonModel reason) => reason switch
    {
        PreAdviceDepartureReasonModel.FinishedGoods => PreAdviceDepartureReason.FinishedGoods,
        PreAdviceDepartureReasonModel.UnusedMaterial => PreAdviceDepartureReason.UnusedMaterial,
        PreAdviceDepartureReasonModel.Transfer => PreAdviceDepartureReason.Transfer,
        PreAdviceDepartureReasonModel.Scrap => PreAdviceDepartureReason.Scrap,
        PreAdviceDepartureReasonModel.Other => PreAdviceDepartureReason.Other,
        _ => PreAdviceDepartureReason.Other
    };

    public static MaterialPreAdvice ToBusiness(this PreAdviceModel model) => new()
    {
        ContainerId = model.ContainerId,
        DepartureReason = model.DepartureReason.ToBusiness()
    };
    #endregion
}
