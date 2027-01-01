using System;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EnumCollections;

/// <summary>
/// Converts a <see cref="SmallEnumSet{T}"/> to and from a JSON array of <typeparamref name="T"/> values.
/// </summary>
/// <typeparam name="T">The enum type of elements in the set (at most 64 distinct defined values).</typeparam>
/// <remarks>
/// <para>
/// This converter is trimming- and NativeAOT-compatible. Register it on <see cref="JsonSerializerOptions.Converters"/>,
/// via <see cref="JsonConverterAttribute"/> on a property or parameter, or via
/// <see cref="JsonSourceGenerationOptionsAttribute.Converters"/> on a <see cref="JsonSerializerContext"/>.
/// </para>
/// <para>
/// Element serialization honors any <see cref="JsonConverter{T}"/> configured in <see cref="JsonSerializerOptions"/>
/// (such as <see cref="JsonStringEnumConverter"/> or <see cref="JsonStringEnumConverter{TEnum}"/>), falling back to
/// numeric enum values when no custom converter is configured. Deserialization validates that every element is a
/// defined member of <typeparamref name="T"/> and throws <see cref="JsonException"/> otherwise.
/// </para>
/// </remarks>
public sealed class SmallEnumSetJsonConverter<T> : JsonConverter<SmallEnumSet<T>>
    where T : struct, Enum
{
    /// <summary>
    /// Reads and converts a JSON array of <typeparamref name="T"/> elements into a <see cref="SmallEnumSet{T}"/>.
    /// </summary>
    /// <param name="reader">The UTF-8 JSON reader positioned at the start of the JSON array.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options to use when deserializing enum elements.</param>
    /// <returns>A <see cref="SmallEnumSet{T}"/> containing the deserialized enum elements.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="JsonException">The JSON token is not an array, an element cannot be converted to <typeparamref name="T"/>, an element is not a defined member of <typeparamref name="T"/>, or the JSON ends unexpectedly.</exception>
    public override SmallEnumSet<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        SmallEnumSet<T>.ThrowIfTooLarge();

        if (reader.TokenType != JsonTokenType.StartArray)
            throw new JsonException($"Expected start of JSON array for SmallEnumSet<{typeof(T).Name}>, but found {reader.TokenType}.");

        var bits = 0UL;
        JsonConverter<T>? elementConverter = null;
        var resolvedConverter = false;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndArray)
                return SmallEnumSet<T>.FromBits(bits);

            if (!resolvedConverter)
            {
                elementConverter = GetElementConverter(options);
                resolvedConverter = true;
            }

            var value = elementConverter is not null
                ? elementConverter.Read(ref reader, typeof(T), options)
                : ReadNumeric(ref reader);

            if (!EnumMetadata<T>.TryGetBitPosition(value, out var bit))
                throw new JsonException($"Value '{value}' is not a defined member of enum '{typeof(T).Name}'.");

            bits |= 1UL << bit;
        }

        throw new JsonException($"Unexpected end of JSON while reading SmallEnumSet<{typeof(T).Name}>.");
    }

    /// <summary>
    /// Writes a <see cref="SmallEnumSet{T}"/> as a JSON array of <typeparamref name="T"/> elements in ascending numerical order.
    /// </summary>
    /// <param name="writer">The UTF-8 JSON writer to write to.</param>
    /// <param name="value">The set to serialize.</param>
    /// <param name="options">The serializer options to use when serializing enum elements.</param>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> or <paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public override void Write(Utf8JsonWriter writer, SmallEnumSet<T> value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);

        var enumerator = value.GetEnumerator();

        writer.WriteStartArray();
        if (enumerator.MoveNext())
        {
            var elementConverter = GetElementConverter(options);
            do
            {
                var item = enumerator.Current;
                if (elementConverter is not null)
                    elementConverter.Write(writer, item, options);
                else
                    WriteNumeric(writer, item);
            } while (enumerator.MoveNext());
        }
        writer.WriteEndArray();
    }

    private static JsonConverter<T>? GetElementConverter(JsonSerializerOptions options)
    {
        if (options.TypeInfoResolver is not null &&
            options.TryGetTypeInfo(typeof(T), out var typeInfo) &&
            typeInfo.Converter is JsonConverter<T> converter)
        {
            return converter;
        }

        var converters = options.Converters;
        for (var i = 0; i < converters.Count; i++)
        {
            var candidate = converters[i];
            if (candidate is JsonConverter<T> typedConverter)
                return typedConverter;

            if (candidate is JsonConverterFactory factory &&
                factory.CanConvert(typeof(T)) &&
                factory.CreateConverter(typeof(T), options) is JsonConverter<T> created)
            {
                return created;
            }
        }

        return null;
    }

    private static T ReadNumeric(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.Number)
            throw new JsonException($"Expected JSON number for enum '{typeof(T).Name}', but found {reader.TokenType}.");

        switch (EnumMetadata<T>.UnderlyingTypeCode)
        {
            case TypeCode.Int32:
                if (reader.TryGetInt32(out var i32))
                    return Unsafe.As<int, T>(ref i32);
                break;
            case TypeCode.Byte:
                if (reader.TryGetByte(out var u8))
                    return Unsafe.As<byte, T>(ref u8);
                break;
            case TypeCode.SByte:
                if (reader.TryGetSByte(out var i8))
                    return Unsafe.As<sbyte, T>(ref i8);
                break;
            case TypeCode.Int16:
                if (reader.TryGetInt16(out var i16))
                    return Unsafe.As<short, T>(ref i16);
                break;
            case TypeCode.UInt16:
                if (reader.TryGetUInt16(out var u16))
                    return Unsafe.As<ushort, T>(ref u16);
                break;
            case TypeCode.UInt32:
                if (reader.TryGetUInt32(out var u32))
                    return Unsafe.As<uint, T>(ref u32);
                break;
            case TypeCode.Int64:
                if (reader.TryGetInt64(out var i64))
                    return Unsafe.As<long, T>(ref i64);
                break;
            case TypeCode.UInt64:
                if (reader.TryGetUInt64(out var u64))
                    return Unsafe.As<ulong, T>(ref u64);
                break;
        }

        throw new JsonException($"Numeric value is out of range for enum '{typeof(T).Name}'.");
    }

    private static void WriteNumeric(Utf8JsonWriter writer, T value)
    {
        switch (EnumMetadata<T>.UnderlyingTypeCode)
        {
            case TypeCode.Int32:
                writer.WriteNumberValue(Unsafe.As<T, int>(ref value));
                break;
            case TypeCode.Byte:
                writer.WriteNumberValue(Unsafe.As<T, byte>(ref value));
                break;
            case TypeCode.SByte:
                writer.WriteNumberValue(Unsafe.As<T, sbyte>(ref value));
                break;
            case TypeCode.Int16:
                writer.WriteNumberValue(Unsafe.As<T, short>(ref value));
                break;
            case TypeCode.UInt16:
                writer.WriteNumberValue(Unsafe.As<T, ushort>(ref value));
                break;
            case TypeCode.UInt32:
                writer.WriteNumberValue(Unsafe.As<T, uint>(ref value));
                break;
            case TypeCode.Int64:
                writer.WriteNumberValue(Unsafe.As<T, long>(ref value));
                break;
            case TypeCode.UInt64:
                writer.WriteNumberValue(Unsafe.As<T, ulong>(ref value));
                break;
            default:
                throw new NotSupportedException($"Unsupported enum underlying type '{typeof(T).GetEnumUnderlyingType()}'.");
        }
    }
}
