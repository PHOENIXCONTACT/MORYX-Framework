// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using Moryx.Material.Linking;
using Moryx.Orders;
using Moryx.Serialization;

namespace Moryx.Material.Integrations.Orders;

/// <summary>
/// Reference wrapper for an <see cref="Order"/> business object owned by the order integration.
/// </summary>
/// <remarks>
/// Creates a new <see cref="OrderReference"/> in <see cref="ReferenceState.Initialized"/>.
/// </remarks>
[DataContract]
public class OrderReference(string orderNumber, string? operationNumber = null) : Reference
{
    /// <summary>
    /// Identifying order number mapped from <see cref="Operation.Order"/>
    /// </summary>
    [DataMember, EntrySerialize, ReadOnly(true)]
    [Display(Name = "Order Number", Description = "Identifying number of the linked production order.")]
    public string OrderNumber { get; protected set; } = orderNumber ?? throw new ArgumentNullException(nameof(orderNumber));

    /// <summary>
    /// Identifying operation number mapped from <see cref="Operation.Number"/>, null if operation is not specified
    /// </summary>
    [DataMember, EntrySerialize, ReadOnly(true)]
    [Display(Name = "Operation Number", Description = "Identifying operation number within the order, or null if not specified.")]
    public string? OperationNumber { get; protected set; } = operationNumber;

    /// <summary>
    /// Cached operation status, mapped from the underlying business object <see cref="Operation.State"/> when active.
    /// This information is reset when the reference is not actively maintained.
    /// </summary>
    [EntrySerialize, ReadOnly(true)]
    [Display(Name = "Status", Description = "Cached operation state classification, available when the reference is active.")]
    public OperationStateClassification? Status { get; protected set; }

    /// <summary>
    /// Cached operation source, mapped from the underlying business object <see cref="Operation.Source"/> when active.
    /// This information is reset when the reference is not actively maintained.
    /// </summary>
    public IOperationSource? Source { get; protected set; }

    /// <inheritdoc />
    public override bool Matches(Reference? other) => other is OrderReference order
        && OrderNumber == order.OrderNumber && OperationNumber == order.OperationNumber;

    /// <inheritdoc />
    public override string ToString()
    {
        var number = OperationNumber is null ? $"{OrderNumber}" : $"{OrderNumber}-{OperationNumber}";
        return $"Order '{number}' ({Status})";
    }
}
