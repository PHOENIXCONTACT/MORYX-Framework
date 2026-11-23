// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.Serialization;

namespace Moryx.Material.Linking;

/// <summary>
/// Encodes a <see cref="Reference"/> as a plain string using its <see cref="object.ToString"/> method,
/// or the literal <c>"None"</c> when the value is <c>null</c>.
/// </summary>
internal sealed class ReferenceEntryEncoder : EntryEncoderBase
{
    /// <inheritdoc />
    public override bool CanEncode(Type memberType) => typeof(Reference).IsAssignableFrom(memberType);

    /// <inheritdoc />
    public override Entry Encode(object value, EntryEncoderContext context) => new()
    {
        Value = new EntryValue
        {
            Type = EntryValueType.String,
            Current = value?.ToString() ?? "None"
        }
    };

    /// <inheritdoc />
    public override object Decode(Entry entry, object currentValue, EntryEncoderContext context) => currentValue;
}
