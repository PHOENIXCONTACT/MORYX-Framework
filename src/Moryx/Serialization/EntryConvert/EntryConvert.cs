// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using Moryx.Tools;

namespace Moryx.Serialization;

/// <summary>
/// Non-generated part of the customSerialization helper
/// </summary>
public static partial class EntryConvert
{
    partial class EntryConvertContext
    {
        public Dictionary<int, Entry> VisitedHash { get; set; } = [];
        public Dictionary<int, Entry> PrototypesHash { get; set; } = [];
        public List<(object, Entry)> TrackedPrototypes { get; set; } = [];
    }

    /// <summary>
    /// Default strategy instance
    /// </summary>
    private static readonly ICustomSerialization _serialization = new DefaultSerialization();

    /// <summary>
    /// Check if a certain type is what we consider a collection
    /// </summary>
    public static bool IsCollection(Type propertyType)
    {
        return typeof(IEnumerable).IsAssignableFrom(propertyType) && typeof(string) != propertyType;
    }

    /// <summary>
    /// Check if the property type represents a dictionary
    /// </summary>
    public static bool IsDictionary(Type collectionType)
    {
        if (typeof(IDictionary).IsAssignableFrom(collectionType))
        {
            return true;
        }

        return collectionType.IsGenericType
               && collectionType.GetGenericTypeDefinition() == typeof(IDictionary<,>);
    }

    /// <summary>
    /// Check if the type is either a value type or a string
    /// </summary>
    public static bool ValueOrStringType(Type propertyType)
    {
        return propertyType.IsValueType || propertyType == typeof(string);
    }

    /// <summary>
    /// Helper method to determine the element type of arrays or lists
    /// </summary>
    public static Type ElementType(Type collectionType)
    {
        // If it is a dictionary create a key value pair
        if (IsDictionary(collectionType))
        {
            return collectionType.GenericTypeArguments[1];
        }

        // otherwise create the element's type. List<Test> --> Test
        return collectionType.IsArray ? collectionType.GetElementType() : collectionType.GenericTypeArguments[0];
    }

    #region Encode

    /// <summary>
    /// Convert a single property into a simple entry
    /// </summary>
    /// <returns>Converted property</returns>
    public static Entry EncodeProperty(PropertyInfo property)
    {
        return EncodeProperty(property, _serialization, null);
    }

    /// <summary>
    /// Convert a single property into a derived type of entry using a custom strategy
    /// </summary>
    /// <returns>Converted property</returns>
    public static Entry EncodeProperty(PropertyInfo property, ICustomSerialization customSerialization) => EncodeProperty(property, customSerialization, null);

    /// <summary>
    /// Convert a single property into a derived type of entry using a custom strategy
    /// </summary>
    /// <returns>Converted property</returns>
    public static Entry EncodeProperty(PropertyInfo property, ICustomSerialization customSerialization, object instance)
    {
        return EncodeProperty(property, customSerialization, instance, new EntryConvertContext());
    }

    private static Entry EncodeProperty(PropertyInfo property, ICustomSerialization customSerialization, object instance, EntryConvertContext context)
    {
        var encoder = customSerialization.GetEncoder(property.PropertyType, property);
        if (encoder == null)
        {
            return DefaultPropertyEncoding(property, customSerialization, context, instance);
        }

        if (!EntryConvertHelper.TryGetValue(property, instance, out var value))
        {
            var faulty = DefaultPropertyEncoding(property, customSerialization, context, instance);
            faulty.Value.Type = EntryValueType.Exception;
            faulty.Value.Current = value.ToString();
            return faulty;
        }

        return EncodePropertyWith(encoder, customSerialization, property, instance, value);
    }

    /// <summary>
    /// Convert a single property without <see cref="EntryEncoderBase"/>
    /// </summary>
    private static Entry DefaultPropertyEncoding(PropertyInfo property, ICustomSerialization customSerialization, EntryConvertContext context, object instance = default)
    {
        // Fill with default if entry is null
        var entry = CreateFromProperty(property, customSerialization);
        entry.Value = CreateEntryValue(property, customSerialization, instance);

        // No prototypes for readonly entries or entries without flexible sub-entries
        if (entry.Value.IsReadOnly || entry.Value.Type != EntryValueType.Collection && entry.Value.Type != EntryValueType.Class)
        {
            return entry;
        }

        // Determine and convert prototypes
        AddPrototypes(entry, property.PropertyType, property, customSerialization, instance, context);

        return entry;
    }

    private static Entry CreateFromProperty(PropertyInfo property, ICustomSerialization serialization) => new Entry
    {
        Identifier = property.Name,
        DisplayName = property.GetDisplayName() ?? property.Name,
        Description = property.GetDescription(),
        Validation = serialization.CreateValidation(property.PropertyType, property)
    };

    /// <see cref="ICustomSerialization"/>
    private static EntryValue CreateEntryValue(PropertyInfo property, ICustomSerialization customSerialization, object instance = null)
    {
        // Prepare object
        var entryValue = new EntryValue
        {
            Type = TransformType(property.PropertyType),
            UnitType = customSerialization.GetUnitTypeByAttributes(property),
            IsReadOnly = EntryConvertHelper.IsReadOnly(property),
            Possible = customSerialization.PossibleValues(property.PropertyType, property, instance)
        };

        // Get most basic default
        var defaultAttribute = property.GetCustomAttribute<DefaultValueAttribute>();
        if (defaultAttribute != null)
        {
            entryValue.Default = defaultAttribute.Value.ToString();
        }
        else if (entryValue.Possible != null && entryValue.Possible.Length >= 1)
        {
            entryValue.Default = entryValue.Possible[0].Key;
        }
        else if (property.PropertyType.IsValueType && entryValue.Type != EntryValueType.Struct)
        {
            var underlyingType = Nullable.GetUnderlyingType(property.PropertyType);
            var defaultInstance = Activator.CreateInstance(underlyingType ?? property.PropertyType);
            entryValue.Default = ConvertToString(defaultInstance, customSerialization.FormatProvider);
        }
        // Value types should have the default value as current value (except decomposed structs)
        if (ValueOrStringType(property.PropertyType) && entryValue.Type != EntryValueType.Struct)
        {
            entryValue.Current = ConvertToString(entryValue.Default, customSerialization.FormatProvider);
        }

        return entryValue;
    }

    /// <summary>
    /// Add the prototypes for possible values to an entry. Collections with an item encoder use the prototypes
    /// of the encoder and offer them as possible values for new items.
    /// </summary>
    private static void AddPrototypes(Entry entry, Type memberType, ICustomAttributeProvider attributeProvider,
        ICustomSerialization customSerialization, object instance, EntryConvertContext context)
    {
        var itemEncoder = IsCollection(memberType) ? customSerialization.GetItemEncoder(memberType, attributeProvider) : null;
        if (itemEncoder is null)
        {
            entry.Prototypes.AddRange(Prototypes(memberType, attributeProvider, customSerialization, context, instance));
            return;
        }

        var prototypes = ItemPrototypes(itemEncoder, memberType, attributeProvider, customSerialization, instance);
        entry.Prototypes.AddRange(prototypes);
        entry.Value.Possible = prototypes
            .Select(p => new EntryPossible { Key = p.Identifier, DisplayName = p.DisplayName, Description = p.Description })
            .ToArray();
    }

    /// <summary>
    /// Create the prototypes of an item encoder, which are either the prototypes of the encoded empty item
    /// or the encoded empty item itself
    /// </summary>
    private static IReadOnlyList<Entry> ItemPrototypes(EntryEncoderBase itemEncoder, Type memberType,
        ICustomAttributeProvider attributeProvider, ICustomSerialization customSerialization, object instance)
    {
        var context = CreateItemContext(memberType, attributeProvider, customSerialization, instance);
        var emptyItem = EncodeWith(itemEncoder, context, null, CreateFromType(context.MemberType, customSerialization));
        if (emptyItem.Prototypes.Count > 0)
        {
            return emptyItem.Prototypes;
        }

        emptyItem.Identifier = context.MemberType.Name;
        return [emptyItem];
    }

    /// <summary>
    /// Create prototypes for possible values of an entry
    /// </summary>
    private static IEnumerable<Entry> Prototypes(Type memberType, ICustomAttributeProvider customAttributeProvider, ICustomSerialization customSerialization,
        EntryConvertContext context, object instance = null)
    {
        var possibleElementValues = IsCollection(memberType)
            ? customSerialization.PossibleElementValues(memberType, customAttributeProvider)
            : customSerialization.PossibleValues(memberType, customAttributeProvider, instance);

        var validation = customSerialization.CreateValidation(memberType, customAttributeProvider);
        foreach (var prototype in customSerialization.Prototypes(memberType, customAttributeProvider))
        {
            var prototypeEntry = new Entry
            {
                Identifier = prototype.Key,
                Validation = validation
            };

            var prototypeType = prototype.Prototype.GetType();
            if (ValueOrStringType(prototypeType) || IsDictionary(prototypeType))
            {
                var result = Prototype(prototype, customSerialization, context);
                prototypeEntry.Prototypes = result.Prototypes;
                prototypeEntry.SubEntries = result.SubEntries;
                prototypeEntry.Description = result.Description;
                prototypeEntry.Value = result.Value;
                prototypeEntry.Value.Possible = possibleElementValues;
                yield return prototypeEntry;
            }
            else
            {
                var hashString = prototype.Prototype.GetHashCode();
                if (context.PrototypesHash.TryGetValue(hashString, out var match))
                {
                    yield return match;
                }
                else
                {
                    context.TrackedPrototypes.Add((prototype.Prototype, prototypeEntry));
                    context.PrototypesHash.Add(hashString, prototypeEntry);
                    var result = Prototype(prototype, customSerialization, context);
                    prototypeEntry.Prototypes = result.Prototypes;
                    prototypeEntry.SubEntries = result.SubEntries;
                    prototypeEntry.Description = result.Description;
                    prototypeEntry.Value = result.Value;
                    prototypeEntry.Value.Possible = possibleElementValues;
                    yield return prototypeEntry;
                }
            }
        }
    }

    /// <summary>
    /// Encode a property using an <see cref="EntryEncoderBase"/>
    /// </summary>
    private static Entry EncodePropertyWith(EntryEncoderBase encoder, ICustomSerialization customSerialization,
        PropertyInfo property, object instance = default, object value = default)
    {
        var context = new EntryEncoderContext(property.PropertyType, property, customSerialization, instance);
        var encoded = EncodeWith(encoder, context, value, CreateFromProperty(property, customSerialization));
        encoded.Value.IsReadOnly |= EntryConvertHelper.IsReadOnly(property);

        return encoded;
    }

    private static Entry EncodeWith(EntryEncoderBase encoder, EntryEncoderContext context, object value, Entry metadata)
    {
        var encoded = encoder.Encode(value, context);

        encoded.Identifier = metadata.Identifier;
        encoded.DisplayName ??= metadata.DisplayName;
        encoded.Description ??= metadata.Description;
        encoded.Validation = metadata.Validation;

        return encoded;
    }

    /// <summary>
    /// Create a prototype entry for a certain type using <see cref="DefaultSerialization"/>
    /// </summary>
    public static Entry Prototype(EntryPrototype prototype) => Prototype(prototype, _serialization);

    /// <summary>
    /// Create a prototype entry for a certain type
    /// </summary>
    public static Entry Prototype(EntryPrototype type, ICustomSerialization customSerialization)
    {
        return Prototype(type, customSerialization, new());
    }

    private static Entry Prototype(EntryPrototype type, ICustomSerialization customSerialization, EntryConvertContext context)
    {
        Entry encoded;
        var transformedType = TransformType(type.Prototype.GetType());
        if (transformedType != EntryValueType.Class)
        {
            var value = type.Prototype.ToString();
            var valueType = type.Prototype.GetType();
            encoded = new Entry
            {
                DisplayName = valueType.Name,
                Identifier = Entry.CreatedIdentifier,
                Value = new EntryValue
                {
                    Current = value,
                    Default = value,
                    Type = TransformType(valueType)
                }
            };
        }
        else
        {
            encoded = EncodeObject(type.Prototype, customSerialization, context);
        }

        return encoded;
    }

    /// <summary>
    /// Convert class into a list of entries using default strategy
    /// </summary>
    public static Entry EncodeClass(Type objType)
    {
        return EncodeClass(objType, _serialization);
    }

    /// <summary>
    /// Convert class into a list of generic entries using custom strategy
    /// </summary>
    public static Entry EncodeClass(Type objType, ICustomSerialization customSerialization)
    {
        return EncodeClass(objType, customSerialization, new());
    }

    private static Entry EncodeClass(Type objType, ICustomSerialization customSerialization, EntryConvertContext context)
    {
        var hash = objType.GetHashCode();
        if (context.VisitedHash.TryGetValue(hash, out var encoded))
        {
            return encoded;
        }

        var encodedClass = CreateFromType(objType, customSerialization);
        context.VisitedHash.Add(hash, encodedClass);
        var filtered = customSerialization.GetProperties(objType);
        foreach (var property in filtered)
        {
            // Encoders encode the complete entry
            var encoder = customSerialization.GetEncoder(property.PropertyType, property);
            if (encoder is not null)
            {
                encodedClass.SubEntries.Add(EncodePropertyWith(encoder, customSerialization, property));
                continue;
            }

            var converted = DefaultPropertyEncoding(property, customSerialization, context);
            // Assign default to current
            var value = converted.Value;
            value.Current = ConvertToString(value.Default, customSerialization.FormatProvider);
            // Recursive call for classes
            if (converted.Value.Type == EntryValueType.Class)
            {
                // Convert sub entries for classes
                var subentry = EncodeClass(property.PropertyType, customSerialization, context);
                converted.SubEntries.AddRange(subentry.SubEntries);
            }

            encodedClass.SubEntries.Add(converted);
        }

        return encodedClass;
    }

    /// <summary>
    /// Convert object instance using default strategy
    /// </summary>
    public static Entry EncodeObject(object instance)
    {
        return EncodeObject(instance, _serialization);
    }

    /// <summary>
    /// Convert object instance using custom strategy
    /// </summary>
    public static Entry EncodeObject(object instance, ICustomSerialization customSerialization)
    {
        return EncodeObject(instance, customSerialization, new());
    }

    private static Entry EncodeObject(object instance, ICustomSerialization customSerialization, EntryConvertContext context)
    {
        var instanceType = instance.GetType();
        var hashString = instance.GetHashCode();
        if (context.VisitedHash.TryGetValue(hashString, out var valueEntry))
        {
            return valueEntry;
        }
        if (context.TrackedPrototypes.Count > 1 && context.TrackedPrototypes.Any(x => x.Item1 == instance || x.Item1.Equals(instance)))
        {
            return context.TrackedPrototypes.Find(x => x.Item1 == instance).Item2;
        }

        // Encoders encode the complete entry
        var instanceEncoder = customSerialization.GetEncoder(instanceType, instanceType);
        if (instanceEncoder is not null)
        {
            return EncodeConvertedInstance(instanceEncoder, customSerialization, instance);
        }

        var isValueType = ValueOrStringType(instanceType);
        var converted = CreateFromType(instanceType, customSerialization);
        context.VisitedHash.Add(hashString, converted);

        // Value or string are easily value encoded
        if (isValueType)
        {
            converted.Value.Current = ConvertToString(instance, customSerialization.FormatProvider);
            return converted;
        }

        // Collections are encoded as a root entry with subentries
        if (converted.Value.Type == EntryValueType.Collection)
        {
            converted.SubEntries.AddRange(EncodeItems(instance, instanceType, instanceType, customSerialization, null));
            return converted;
        }

        // Classes are encoded per-property recursively
        var filtered = customSerialization.GetProperties(instance.GetType());
        foreach (var property in filtered)
        {
            var propertyType = property.PropertyType;
            var isFaulty = !EntryConvertHelper.TryGetValue(property, instance, out var value);
            if (value is not null && context.VisitedHash.TryGetValue(value.GetHashCode(), out var match))
            {
                converted.SubEntries.Add(match);
                continue;
            }

            // Encoders encode the complete entry
            var encoder = customSerialization.GetEncoder(propertyType, property);
            if (encoder is not null && !isFaulty)
            {
                converted.SubEntries.Add(EncodePropertyWith(encoder, customSerialization, property, instance, value));
                continue;
            }

            var convertedProperty = DefaultPropertyEncoding(property, customSerialization, context, instance);
            // Change type in case of exception
            if (isFaulty)
            {
                convertedProperty.Value.Type = EntryValueType.Exception;
            }

            switch (convertedProperty.Value.Type)
            {
                case EntryValueType.Collection:
                    // Get collection and iterate if it has entries
                    if (value == null)
                    {
                        break;
                    }

                    convertedProperty.SubEntries.AddRange(EncodeItems(value, propertyType, property, customSerialization, instance));
                    break;
                case EntryValueType.Class:

                    if (value is null)
                    {
                        break;
                    }
                    var subEntry = EncodeObject(value, customSerialization, context);
                    convertedProperty.Value.Current = ConvertToString(subEntry.Value.Current, customSerialization.FormatProvider);
                    convertedProperty.SubEntries = subEntry.SubEntries;
                    break;
                case EntryValueType.Exception:
                    convertedProperty.Value.Current = (value as Exception)?.ToString() ?? string.Empty;
                    break;
                case EntryValueType.Stream:
                    if (value is Stream stream)
                    {
                        if (stream.CanSeek)
                        {
                            stream.Seek(0, SeekOrigin.Begin);
                        }

                        convertedProperty.Value.Current = EntryConvertHelper.ConvertToBase64(stream);
                    }
                    break;
                default:
                    convertedProperty.Value.Current = ConvertToString(value ?? convertedProperty.Value.Default, customSerialization.FormatProvider);
                    break;
            }
            converted.SubEntries.Add(convertedProperty);
            context.TrackedPrototypes.Clear();
            context.PrototypesHash.Clear();
        }
        context.VisitedHash.Remove(hashString);
        return converted;
    }

    private static IEnumerable<Entry> EncodeItems(object collection, Type memberType, ICustomAttributeProvider attributeProvider,
        ICustomSerialization customSerialization, object instance)
    {
        var entryEncoder = customSerialization.GetItemEncoder(memberType, attributeProvider);
        var itemEncoder = entryEncoder is null ? null
            : CreateItemEncoder(entryEncoder, memberType, attributeProvider, customSerialization, instance);

        var collectionStrategy = CreateStrategy(collection, collection, memberType, customSerialization, itemEncoding: itemEncoder);
        var entries = collectionStrategy.Serialize();
        if (entryEncoder is not null)
        {
            // Encoders define the possible values of their items
            return entries;
        }

        var possibleElementValues = customSerialization.PossibleElementValues(memberType, attributeProvider);
        return entries.Select(entry =>
        {
            entry.Value.Possible = possibleElementValues;
            return entry;
        });
    }

    private static Func<object, Entry> CreateItemEncoder(EntryEncoderBase itemEncoder, Type memberType,
        ICustomAttributeProvider attributeProvider, ICustomSerialization customSerialization, object instance)
    {
        var context = CreateItemContext(memberType, attributeProvider, customSerialization, instance);
        return item =>
        {
            var metadata = CreateFromType(context.MemberType, customSerialization);
            // Items not named by the encoder are named by the item itself instead of the item type
            if (item is not null)
            {
                metadata.DisplayName = EntryConvertHelper.GetItemName(item);
            }

            return EncodeWith(itemEncoder, context, item, metadata);
        };
    }

    private static EntryEncoderContext CreateItemContext(Type memberType, ICustomAttributeProvider attributeProvider,
        ICustomSerialization customSerialization, object instance)
    {
        EntryConvertHelper.TryGetElementType(memberType, out var elementType);
        return new EntryEncoderContext(elementType, attributeProvider, customSerialization, instance)
        {
            Target = EntryEncoderTarget.Items
        };
    }

    /// <summary>
    /// Encode an object instance using an <see cref="EntryEncoderBase"/> for its type
    /// </summary>
    private static Entry EncodeConvertedInstance(EntryEncoderBase encoder, ICustomSerialization customSerialization, object instance)
    {
        var instanceType = instance.GetType();
        var context = new EntryEncoderContext(instanceType, instanceType, customSerialization, null);
        return EncodeWith(encoder, context, instance, CreateFromType(instanceType, customSerialization));
    }

    /// <summary>
    /// Create basic <see cref="Entry"/> instance for a given object type
    /// </summary>
    private static Entry CreateFromType(Type objectType, ICustomSerialization serialization)
    {
        var entry = new Entry
        {
            DisplayName = objectType.GetDisplayName() ?? objectType.Name,
            Identifier = objectType.Name,
            Value = new EntryValue
            {
                Current = objectType.Name,
                Default = objectType.Name,
                Type = TransformType(objectType)
            },
            Validation = serialization.CreateValidation(objectType, objectType),
            Description = objectType.GetDescription()
        };
        return entry;
    }

    /// <summary>
    /// Encode a <see cref="MethodBase"/> to the transmittable <see cref="MethodEntry"/>
    /// using <see cref="DefaultSerialization"/>
    /// </summary>
    /// <param name="method">Method to encode</param>
    /// <returns>Encoded method entry</returns>
    public static MethodEntry EncodeMethod(MethodBase method)
    {
        return EncodeMethod(method, _serialization, null);
    }

    /// <summary>
    /// Encode a <see cref="MethodBase"/> to the transmittable <see cref="MethodEntry"/>
    /// </summary>
    public static MethodEntry EncodeMethod(MethodBase method, ICustomSerialization serialization) => EncodeMethod(method, serialization, null);

    /// <summary>
    /// Encode a <see cref="MethodBase"/> to the transmittable <see cref="MethodEntry"/>
    /// </summary>
    public static MethodEntry EncodeMethod(MethodBase method, ICustomSerialization serialization, object instance)
    {
        var methodEntry = new MethodEntry
        {
            Name = method.Name,
            IsConstructor = method.IsConstructor,
            DisplayName = method.GetDisplayName() ?? method.Name,
            Description = method.GetDescription(),
            Parameters = new Entry
            {
                DisplayName = "Root",
                Identifier = "Root",
                Value = new EntryValue { Type = EntryValueType.Class },
                SubEntries = method.GetParameters().Select(p => ConvertParameter(p, serialization, instance)).ToList()
            }
        };

        // Constructors have no return type
        if (method is MethodInfo methodInfo)
        {
            methodEntry.IsAsync = EntryConvertHelper.IsAsyncMethod(methodInfo);
        }

        return methodEntry;
    }

    /// <summary>
    /// Encode all methods of an object using <see cref="DefaultSerialization"/>
    /// </summary>
    public static IEnumerable<MethodEntry> EncodeMethods(object source)
    {
        return EncodeMethods(source, _serialization);
    }

    /// <summary>
    /// Encode all methods of an object using a custom customSerialization
    /// </summary>
    public static IEnumerable<MethodEntry> EncodeMethods(object source, ICustomSerialization serialization)
    {
        var methods = serialization.GetMethods(source.GetType());
        return methods.Select(m => EncodeMethod(m, serialization, source));
    }

    /// <summary>
    /// Encode all methods of class using <see cref="DefaultSerialization"/>
    /// </summary>
    public static IEnumerable<MethodEntry> EncodeMethods(Type objType)
    {
        return EncodeMethods(objType, _serialization);
    }

    /// <summary>
    /// Encode all methods of a type using a custom customSerialization
    /// </summary>
    public static IEnumerable<MethodEntry> EncodeMethods(Type objType, ICustomSerialization serialization)
    {
        var methods = serialization.GetMethods(objType);
        return methods.Select(m => EncodeMethod(m, serialization));
    }

    /// <summary>
    /// Encode all constructors of a class
    /// </summary>
    public static IEnumerable<MethodEntry> EncodeConstructors(Type objType)
    {
        return EncodeConstructors(objType, _serialization);
    }

    /// <summary>
    /// Encode all constructors of a class
    /// </summary>
    public static IEnumerable<MethodEntry> EncodeConstructors(Type objType, ICustomSerialization serialization)
    {
        var constructors = objType.GetConstructors();
        return constructors.Select(c => EncodeMethod(c, serialization));
    }

    /// <summary>
    /// Convert a method parameter to our standard <see cref="Entry"/> format
    /// </summary>
    private static Entry ConvertParameter(ParameterInfo parameter, ICustomSerialization serialization, object instance = null)
    {
        var parameterType = parameter.ParameterType;

        // Encoders encode the complete entry
        var encoder = serialization.GetEncoder(parameterType, parameter);
        if (encoder is not null)
        {
            var context = new EntryEncoderContext(parameterType, parameter, serialization, instance);
            return EncodeWith(encoder, context, EntryConvertHelper.DefaultArgument(parameter), CreateFromParameter(parameter, serialization));
        }

        var defaultValue = EntryConvertHelper.DefaultArgument(parameter)?.ToString();
        var parameterModel = CreateFromParameter(parameter, serialization);
        parameterModel.Value = new EntryValue
        {
            Type = TransformType(parameter.ParameterType),
            UnitType = serialization.GetUnitTypeByAttributes(parameter),
            Current = defaultValue,
            Default = defaultValue,
            Possible = serialization.PossibleValues(parameterType, parameter, instance)
        };

        switch (parameterModel.Value.Type)
        {
            case EntryValueType.Class:
                parameterModel.Value.Current = parameterType.Name;
                parameterModel.Prototypes.AddRange(Prototypes(parameterType, parameter, serialization, new(), instance));
                parameterModel.SubEntries = EncodeClass(parameterType, serialization).SubEntries;
                break;
            case EntryValueType.Collection:
                var elemType = ElementType(parameterType);
                parameterModel.Value.Current = elemType.Name;
                AddPrototypes(parameterModel, parameterType, parameter, serialization, instance, new());
                break;
        }

        return parameterModel;
    }

    private static Entry CreateFromParameter(ParameterInfo parameter, ICustomSerialization serialization)
    {
        var entry = new Entry
        {
            Identifier = parameter.Name,
            DisplayName = parameter.GetDisplayName() ?? parameter.Name,
            Description = parameter.GetDescription(),
            Validation = serialization.CreateValidation(parameter.ParameterType, parameter)
        };

        // mark the parameter as required when there is no default value
        entry.Validation.IsRequired = !parameter.HasDefaultValue;

        return entry;
    }

    #endregion

    #region Decode

    /// <summary>
    /// Create typed instance from encoded properties
    /// </summary>
    public static T CreateInstance<T>(Entry encoded)
        where T : class, new()
    {
        var instance = new T();
        UpdateInstance(instance, encoded, _serialization);
        return instance;
    }

    /// <summary>
    /// Create typed instance from encoded properties
    /// </summary>
    public static T CreateInstance<T>(Entry encoded, ICustomSerialization customSerialization)
        where T : class, new()
    {
        var instance = new T();
        UpdateInstance(instance, encoded, customSerialization);
        return instance;
    }

    /// <summary>
    /// Create object instance from config model using entry for specialized types
    /// </summary>
    public static object CreateInstance(Type type, Entry encoded)
    {
        return CreateInstance(type, encoded, _serialization);
    }

    /// <summary>
    /// Create object instance from config model using entry for specialized types
    /// </summary>
    public static object CreateInstance(Type type, Entry encoded, ICustomSerialization customSerialization)
    {
        var instance = customSerialization.CreateInstance(type, encoded);
        return UpdateInstance(instance, encoded, customSerialization);
    }

    /// <summary>
    /// Create object instance from config model using entry for specialized types
    /// </summary>
    public static object CreateInstance(Type type, MethodEntry encodedConstructor)
    {
        return CreateInstance(type, encodedConstructor, _serialization);
    }

    /// <summary>
    /// Create object instance from config model using entry for specialized types
    /// </summary>
    public static object CreateInstance(Type type, MethodEntry encodedConstructor, ICustomSerialization customSerialization)
    {
        // Retrieve the most specific constructor matched by the encoded method entry
        var constructor = (from ctor in type.GetConstructors()
                           let parameters = ctor.GetParameters()
                           where parameters.Length == encodedConstructor.Parameters.SubEntries.Count
                                 && ParametersProvided(parameters, encodedConstructor)
                           select ctor).First();
        var arguments = ConvertArguments(constructor, encodedConstructor, customSerialization);
        var instance = constructor.Invoke(arguments);
        return instance;
    }

    /// <summary>
    /// Update existing object from encoded values
    /// </summary>
    public static object UpdateInstance(object instance, Entry encoded)
    {
        return UpdateInstance(instance, encoded, _serialization);
    }

    /// <summary>
    /// Update existing object from encoded values
    /// </summary>
    public static object UpdateInstance(object instance, Entry encoded, ICustomSerialization customSerialization)
    {
        var filtered = customSerialization.WriteFilter(instance.GetType(), encoded.SubEntries);
        foreach (var mapped in filtered)
        {
            var property = mapped.Property;
            var propertyType = mapped.Property.PropertyType;
            var doNotUpdateProperty = false;

            // Do not operate on faulty properties or read-only properties
            // For security reasons read the flag from the property again
            if (mapped.Entry?.Value.Type == EntryValueType.Exception || property.GetCustomAttribute<ReadOnlyAttribute>()?.IsReadOnly == true)
            {
                continue;
            }

            // Try to read the current value, skip properties with faulty getters
            if (!EntryConvertHelper.TryGetValue(property, instance, out var currentValue))
            {
                continue;
            }

            // Encoders decode the complete entry, members without entry keep their current value
            var encoder = customSerialization.GetEncoder(propertyType, property);
            if (encoder is not null)
            {
                if (mapped.Entry is not null && property.CanWrite)
                {
                    var context = new EntryEncoderContext(propertyType, property, customSerialization, instance);
                    property.SetValue(instance, encoder.Decode(mapped.Entry, currentValue, context));
                }
                continue;
            }

            var value = mapped.Entry == null
                ? customSerialization.DefaultValue(property, currentValue)
                : customSerialization.ConvertValue(propertyType, property, mapped.Entry, currentValue);

            // Value types, strings and streams do not need recursion
            if (ValueOrStringType(propertyType) || typeof(Stream).IsAssignableFrom(propertyType))
            {

            }
            // Update collection from entry
            else if (IsCollection(propertyType) && mapped.Entry != null)
            {
                // Pick collection strategy
                var strategy = CreateStrategy(value, currentValue, propertyType, customSerialization, mapped.Property, instance);
                UpdateCollection(currentValue, mapped.Property.PropertyType, mapped.Property, mapped.Entry, strategy,
                    customSerialization, instance);
                if (strategy is ArrayIListStrategy)
                {
                    doNotUpdateProperty = true;
                }
            }
            // Update class
            else if (propertyType.IsClass)
            {
                UpdateInstance(value, mapped.Entry ?? new Entry(), customSerialization);
            }
            else
            {
                throw new SerializationException($"Unsupported property {property.Name} on {instance.GetType().Name}.");
            }

            // Write new value to property
            if (property.CanWrite && !doNotUpdateProperty)
            {
                mapped.Property.SetValue(instance, value);
            }
        }

        return instance;
    }

    /// <summary>
    /// Update or fill the collection using the mapping entry
    /// </summary>
    private static void UpdateCollection(object currentValue, Type memberType, ICustomAttributeProvider attributeProvider, Entry rootEntry,
        ICollectionStrategy strategy, ICustomSerialization customSerialization, object instance = null)
    {
        var currentCollection = currentValue as ICollection;

        // Encoders decode the complete item
        var itemEncoder = customSerialization.GetItemEncoder(memberType, attributeProvider);
        var itemContext = itemEncoder is null ? null
            : CreateItemContext(memberType, attributeProvider, customSerialization, instance);

        // Loop over the collection and update the entries that are still present
        if (currentCollection != null)
        {
            foreach (var key in strategy.Keys())
            {
                var item = strategy.ElementAt(key);
                var match = rootEntry.SubEntries.Find(se => se.Identifier == key);
                if (match == null)
                {
                    strategy.Removed(key);
                    continue;
                }

                if (itemEncoder is not null)
                {
                    item = itemEncoder.Decode(match, item, itemContext);
                }
                else if (match.Value.Type < EntryValueType.Class)
                {
                    item = CreatePrimitiveOrEnum(memberType, match.Value, customSerialization.FormatProvider);
                }
                else
                {
                    UpdateInstance(item, match, customSerialization);
                }
                strategy.Updated(match, item);
            }
        }

        // Add new entries to the collection
        foreach (var subEntry in rootEntry.SubEntries.Where(se => se.Identifier.ToLower().StartsWith(Entry.CreatedIdentifier.ToLower())))
        {
            object item;
            if (itemEncoder is not null)
            {
                item = itemEncoder.Decode(subEntry, null, itemContext);
            }
            // All value types
            else if (subEntry.Value.Type < EntryValueType.Class)
            {
                // Create value type
                item = CreatePrimitiveOrEnum(memberType, subEntry.Value, customSerialization.FormatProvider);
            }
            else
            {
                // Create and update reference types
                item = customSerialization.CreateInstance(memberType, attributeProvider, subEntry);
                item = UpdateInstance(item, subEntry, customSerialization);
            }
            strategy.Added(subEntry, item);
        }

        // Reorder collection to match the client-side order of entries.
        // Includes both existing and newly created identifiers
        var newKeyOrder = rootEntry.SubEntries
            .Select(se => se.Identifier)
            .ToList();
        strategy.Reorder(newKeyOrder);

        // Finalize all operations
        strategy.Flush();
    }

    /// <summary>
    /// Create object for primitive values like int/string or enums
    /// </summary>
    private static object CreatePrimitiveOrEnum(Type propertyType, EntryValue entryValue, IFormatProvider formatProvider)
    {
        object item;
        // All value types
        if (entryValue.Type < EntryValueType.Enum)
        {
            // Create value type
            item = ToObject(entryValue.Type, entryValue.Current, formatProvider);
        }
        else
        {
            var elementType = ElementType(propertyType);
            item = ToObject(elementType, entryValue.Current, formatProvider);
        }
        return item;
    }

    /// <summary>
    /// Create strategy for collection
    /// </summary>
    private static ICollectionStrategy CreateStrategy(object collection, object currentCollection,
        Type collectionType, ICustomSerialization serialization, ICustomAttributeProvider attributeProvider = null,
        object instance = null, Func<object, Entry> itemEncoding = null)
    {
        ICollectionStrategy strategy;
        if (collectionType.IsArray)
        {
            strategy = new ArrayStrategy((Array)collection, currentCollection as Array, serialization)
            {
                EncodeItem = itemEncoding
            };
        }
        else if (collection is IDictionary dictionary)
        {
            strategy = new DictionaryStrategy(dictionary, serialization) { EncodeItem = itemEncoding };
        }
        else if (collection is IList list)
        {
            if (currentCollection is Array)
            {
                strategy = new ArrayIListStrategy(list, serialization, attributeProvider, instance)
                {
                    EncodeItem = itemEncoding
                };
            }
            else
            {
                strategy = new ListStrategy(list, serialization) { EncodeItem = itemEncoding };
            }
        }
        else
        {
            throw new InvalidOperationException($"Unsupported collection type {collectionType}.");
        }

        return strategy;
    }

    /// <summary>
    /// Invoke a method on the target object using <see cref="DefaultSerialization"/>
    /// </summary>
    public static Entry InvokeMethod(object target, MethodEntry methodEntry)
    {
        return InvokeMethod(target, methodEntry, _serialization);
    }

    /// <summary>
    /// Invoke a method on the target object using custom customSerialization
    /// Async methods are executed asynchronous
    /// </summary>
    public static Task<Entry> InvokeMethodAsync(object target, MethodEntry methodEntry, CancellationToken cancellationToken = default)
    {
        return InvokeMethodAsync(target, methodEntry, _serialization, cancellationToken);
    }

    /// <summary>
    /// Invoke a method on the target object using custom customSerialization
    /// Async methods are executed asynchronous
    /// </summary>
    public static async Task<Entry> InvokeMethodAsync(object target, MethodEntry methodEntry, ICustomSerialization customSerialization,
        CancellationToken cancellationToken = default)
    {
        var method = target.GetType().GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .FirstOrDefault(m => m.Name == methodEntry.Name && (m.IsPublic || m.IsAssembly) && ParametersProvided(m.GetParameters(), methodEntry));
        if (method == null)
        {
            throw new MissingMethodException($"Method {methodEntry.Name} not found on target {target.GetType().Name}.");
        }

        var arguments = ConvertArguments(method, methodEntry, customSerialization, target);
        object invokeResult = null;

        // Also part of MethodEntry but be safer than sorry
        var isAsync = EntryConvertHelper.IsAsyncMethod(method);
        if (isAsync)
        {
            // TODO check cancellationToken usage and pass it to invoked method if possible
            var task = (Task)method.Invoke(target, arguments)!;
            await task;

            var returnType = method.ReturnType;
            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                // Extract T from Task<T>
                var resultProperty = returnType.GetProperty(nameof(Task<>.Result));
                invokeResult = resultProperty!.GetValue(task);
            }
        }
        else
        {
            invokeResult = method.Invoke(target, arguments);
        }

        return invokeResult == null ? null : EncodeObject(invokeResult, customSerialization);
    }

    /// <summary>
    /// Invoke a method on the target object using custom customSerialization
    /// Async methods are synchronized
    /// </summary>
    public static Entry InvokeMethod(object target, MethodEntry methodEntry, ICustomSerialization customSerialization)
    {
        return InvokeMethodAsync(target, methodEntry, customSerialization).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Check if all parameters are provided by the given <see cref="MethodEntry"/>
    /// </summary>
    private static bool ParametersProvided(ParameterInfo[] parameters, MethodEntry encodedMethod)
    {
        var encodedParameters = encodedMethod.Parameters.SubEntries;
        return parameters.All(p => encodedParameters.Any(se => se.Identifier == p.Name));
    }

    /// <summary>
    /// Convert encoded parameters to argument array for method invocation
    /// </summary>
    private static object[] ConvertArguments(MethodBase method, MethodEntry encodedMethod, ICustomSerialization customSerialization,
        object instance = null)
    {
        var parameters = method.GetParameters();
        var arguments = new object[parameters.Length];
        var parameterEntries = encodedMethod.Parameters.SubEntries;

        for (var i = 0; i < parameters.Length; i++)
        {
            var entry = parameterEntries[i];
            var parameter = parameters[i];
            var paramType = parameter.ParameterType;

            // Encoders decode the complete entry, rejected values fall back to the parameter default
            var encoder = customSerialization.GetEncoder(paramType, parameter);
            if (encoder is not null)
            {
                var context = new EntryEncoderContext(paramType, parameter, customSerialization, instance);
                arguments[i] = encoder.Decode(entry, EntryConvertHelper.DefaultArgument(parameter), context);
                continue;
            }

            var argument = customSerialization.ConvertValue(paramType, parameter, entry, null);

            // Value types and strings do not need recursion
            if (ValueOrStringType(paramType))
            {
            }
            // Update collection from entry
            else if (argument is ICollection && entry != null)
            {
                // Pick collection strategy
                var strategy = CreateStrategy(argument, null, paramType, customSerialization);
                UpdateCollection(null, paramType, parameter, entry, strategy, customSerialization, instance);
            }
            // Update class
            else if (paramType.IsClass)
            {
                if (entry == null)
                {
                    UpdateInstance(argument, new Entry(), customSerialization);
                }
                else
                {
                    UpdateInstance(argument, entry, customSerialization);
                }
            }

            arguments[i] = argument;
        }

        return arguments;
    }

    #endregion
}
