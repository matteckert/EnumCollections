using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NUnit.Framework;

namespace EnumCollections.Tests;

[TestFixture]
public partial class SmallEnumSetJsonConverterTests
{
    public enum Bird
    {
        BlueJay = 0,
        Stork = 1,
        Puffin = 2,
        SeaParrot = 2,
        Chicken = 3
    }

    public enum SByteEnum : sbyte { Min = sbyte.MinValue, Zero = 0, Max = sbyte.MaxValue }
    public enum ByteEnum : byte { Zero = 0, Mid = 42, Max = byte.MaxValue }
    public enum Int16Enum : short { Min = short.MinValue, Zero = 0, Max = short.MaxValue }
    public enum UInt16Enum : ushort { Zero = 0, Mid = 1000, Max = ushort.MaxValue }
    public enum UInt32Enum : uint { Zero = 0, Mid = 100_000, Max = uint.MaxValue }
    public enum Int64Enum : long { Min = long.MinValue, Zero = 0, Max = long.MaxValue }
    public enum UInt64Enum : ulong { Zero = 0UL, Mid = 1024UL, Max = ulong.MaxValue }
    public enum EmptyJsonEnum { }

    public sealed class BirdEnvelope
    {
        [JsonConverter(typeof(SmallEnumSetJsonConverter<Bird>))]
        public SmallEnumSet<Bird> Required { get; set; }

        [JsonConverter(typeof(SmallEnumSetJsonConverter<Bird>))]
        public SmallEnumSet<Bird>? Optional { get; set; }
    }

    [JsonSourceGenerationOptions(Converters = [typeof(SmallEnumSetJsonConverter<Bird>)])]
    [JsonSerializable(typeof(SmallEnumSet<Bird>))]
    [JsonSerializable(typeof(BirdEnvelope))]
    internal partial class NumericBirdJsonContext : JsonSerializerContext;

    [JsonSourceGenerationOptions(
        UseStringEnumConverter = true,
        Converters = [typeof(SmallEnumSetJsonConverter<Bird>)])]
    [JsonSerializable(typeof(SmallEnumSet<Bird>))]
    [JsonSerializable(typeof(Bird))]
    [JsonSerializable(typeof(BirdEnvelope))]
    internal partial class StringBirdJsonContext : JsonSerializerContext;

    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        Converters = [typeof(SmallEnumSetJsonConverter<Bird>), typeof(JsonStringEnumConverter<Bird>)])]
    [JsonSerializable(typeof(SmallEnumSet<Bird>))]
    [JsonSerializable(typeof(BirdEnvelope))]
    internal partial class ExplicitStringConverterBirdJsonContext : JsonSerializerContext;

    [Test]
    public void SmallEnumSet_DoesNotHaveJsonConverterAttribute()
    {
        var attr = typeof(SmallEnumSet<>).GetCustomAttribute<JsonConverterAttribute>();
        Assert.That(attr, Is.Null);
    }

    [Test]
    public void RoundTrip_NumericFormat_PreservesElementsInAscendingOrder()
    {
        var options = new JsonSerializerOptions
        {
            Converters = { new SmallEnumSetJsonConverter<Bird>() }
        };

        SmallEnumSet<Bird> set = [Bird.Chicken, Bird.BlueJay, Bird.Puffin];
        var json = JsonSerializer.Serialize(set, options);
        Assert.That(json, Is.EqualTo("[0,2,3]"));

        var deserialized = JsonSerializer.Deserialize<SmallEnumSet<Bird>>(json, options);
        Assert.That(deserialized, Is.EqualTo(set));
    }

    [Test]
    public void RoundTrip_EmptySet_SerializesAsEmptyArray()
    {
        var options = new JsonSerializerOptions
        {
            Converters = { new SmallEnumSetJsonConverter<Bird>() }
        };

        var empty = SmallEnumSet<Bird>.Empty;
        var json = JsonSerializer.Serialize(empty, options);
        Assert.That(json, Is.EqualTo("[]"));

        var deserialized = JsonSerializer.Deserialize<SmallEnumSet<Bird>>(json, options);
        Assert.That(deserialized, Is.EqualTo(empty));
        Assert.That(deserialized.IsEmpty, Is.True);
    }

    [Test]
    public void RoundTrip_EmptyEnum_HandlesEmptyArrayAndRejectsValues()
    {
        var options = new JsonSerializerOptions
        {
            Converters = { new SmallEnumSetJsonConverter<EmptyJsonEnum>() }
        };

        var empty = SmallEnumSet<EmptyJsonEnum>.Empty;
        var json = JsonSerializer.Serialize(empty, options);
        Assert.That(json, Is.EqualTo("[]"));

        var deserialized = JsonSerializer.Deserialize<SmallEnumSet<EmptyJsonEnum>>(json, options);
        Assert.That(deserialized, Is.EqualTo(empty));

        Assert.That(
            () => JsonSerializer.Deserialize<SmallEnumSet<EmptyJsonEnum>>("[0]", options),
            Throws.TypeOf<JsonException>());
    }

    [Test]
    public void RoundTrip_StringEnumConverter_NonGenericAndGeneric()
    {
        var nonGenericOptions = new JsonSerializerOptions
        {
            Converters =
            {
                new JsonStringEnumConverter(),
                new SmallEnumSetJsonConverter<Bird>()
            }
        };

        var genericOptions = new JsonSerializerOptions
        {
            Converters =
            {
                new JsonStringEnumConverter<Bird>(),
                new SmallEnumSetJsonConverter<Bird>()
            }
        };

        SmallEnumSet<Bird> set = [Bird.Stork, Bird.BlueJay, Bird.Chicken];

        var jsonNonGeneric = JsonSerializer.Serialize(set, nonGenericOptions);
        var jsonGeneric = JsonSerializer.Serialize(set, genericOptions);

        Assert.That(jsonNonGeneric, Is.EqualTo("[\"BlueJay\",\"Stork\",\"Chicken\"]"));
        Assert.That(jsonGeneric, Is.EqualTo("[\"BlueJay\",\"Stork\",\"Chicken\"]"));

        Assert.That(JsonSerializer.Deserialize<SmallEnumSet<Bird>>(jsonNonGeneric, nonGenericOptions), Is.EqualTo(set));
        Assert.That(JsonSerializer.Deserialize<SmallEnumSet<Bird>>(jsonGeneric, genericOptions), Is.EqualTo(set));
    }

    [Test]
    public void RoundTrip_StringEnumConverter_HonorsNamingPolicy()
    {
        var options = new JsonSerializerOptions
        {
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase),
                new SmallEnumSetJsonConverter<Bird>()
            }
        };

        SmallEnumSet<Bird> set = [Bird.BlueJay, Bird.Stork];
        var json = JsonSerializer.Serialize(set, options);
        Assert.That(json, Is.EqualTo("[\"blueJay\",\"stork\"]"));

        var deserialized = JsonSerializer.Deserialize<SmallEnumSet<Bird>>(json, options);
        Assert.That(deserialized, Is.EqualTo(set));
    }

    [Test]
    public void Deserialize_AliasesAndDuplicates_AreDeduplicated()
    {
        var numericOptions = new JsonSerializerOptions
        {
            Converters = { new SmallEnumSetJsonConverter<Bird>() }
        };

        var stringOptions = new JsonSerializerOptions
        {
            Converters =
            {
                new JsonStringEnumConverter<Bird>(),
                new SmallEnumSetJsonConverter<Bird>()
            }
        };

        var fromNumeric = JsonSerializer.Deserialize<SmallEnumSet<Bird>>("[2, 0, 2, 0]", numericOptions);
        var fromStrings = JsonSerializer.Deserialize<SmallEnumSet<Bird>>("[\"SeaParrot\", \"Puffin\", \"BlueJay\"]", stringOptions);

        var expected = SmallEnumSet.Of(Bird.BlueJay, Bird.Puffin);
        Assert.That(fromNumeric, Is.EqualTo(expected));
        Assert.That(fromStrings, Is.EqualTo(expected));
        Assert.That(fromStrings.Contains(Bird.SeaParrot), Is.True);
        Assert.That(fromStrings.Count, Is.EqualTo(2));
    }

    [Test]
    public void RoundTrip_AllUnderlyingIntegerTypes()
    {
        AssertRoundTrip(SmallEnumSet.Of(SByteEnum.Min, SByteEnum.Zero, SByteEnum.Max), "[-128,0,127]");
        AssertRoundTrip(SmallEnumSet.Of(ByteEnum.Zero, ByteEnum.Mid, ByteEnum.Max), "[0,42,255]");
        AssertRoundTrip(SmallEnumSet.Of(Int16Enum.Min, Int16Enum.Zero, Int16Enum.Max), "[-32768,0,32767]");
        AssertRoundTrip(SmallEnumSet.Of(UInt16Enum.Zero, UInt16Enum.Mid, UInt16Enum.Max), "[0,1000,65535]");
        AssertRoundTrip(SmallEnumSet.Of(UInt32Enum.Zero, UInt32Enum.Mid, UInt32Enum.Max), "[0,100000,4294967295]");
        AssertRoundTrip(SmallEnumSet.Of(Int64Enum.Min, Int64Enum.Zero, Int64Enum.Max), "[-9223372036854775808,0,9223372036854775807]");
        AssertRoundTrip(SmallEnumSet.Of(UInt64Enum.Zero, UInt64Enum.Mid, UInt64Enum.Max), "[0,1024,18446744073709551615]");

        static void AssertRoundTrip<T>(SmallEnumSet<T> set, string expectedJson) where T : struct, Enum
        {
            var options = new JsonSerializerOptions
            {
                Converters = { new SmallEnumSetJsonConverter<T>() }
            };

            var json = JsonSerializer.Serialize(set, options);
            Assert.That(json, Is.EqualTo(expectedJson));

            var roundTripped = JsonSerializer.Deserialize<SmallEnumSet<T>>(json, options);
            Assert.That(roundTripped, Is.EqualTo(set));

            // Also verify direct converter calls with unconfigured JsonSerializerOptions (numeric fallback path).
            var converter = new SmallEnumSetJsonConverter<T>();
            var bareOptions = new JsonSerializerOptions();

            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                converter.Write(writer, set, bareOptions);
            }

            var directJson = Encoding.UTF8.GetString(stream.ToArray());
            Assert.That(directJson, Is.EqualTo(expectedJson));

            var reader = new Utf8JsonReader(stream.ToArray());
            Assert.That(reader.Read(), Is.True);
            var directRoundTripped = converter.Read(ref reader, typeof(SmallEnumSet<T>), bareOptions);
            Assert.That(directRoundTripped, Is.EqualTo(set));
        }
    }

    [Test]
    public void Deserialize_InvalidEnumValues_ThrowJsonException()
    {
        var numericOptions = new JsonSerializerOptions
        {
            Converters = { new SmallEnumSetJsonConverter<Bird>() }
        };

        var stringOptions = new JsonSerializerOptions
        {
            Converters =
            {
                new JsonStringEnumConverter<Bird>(),
                new SmallEnumSetJsonConverter<Bird>()
            }
        };

        Assert.That(() => JsonSerializer.Deserialize<SmallEnumSet<Bird>>("[99]", numericOptions), Throws.TypeOf<JsonException>());
        Assert.That(() => JsonSerializer.Deserialize<SmallEnumSet<Bird>>("[-1]", numericOptions), Throws.TypeOf<JsonException>());
        Assert.That(() => JsonSerializer.Deserialize<SmallEnumSet<Bird>>("[0, 42]", numericOptions), Throws.TypeOf<JsonException>());

        Assert.That(() => JsonSerializer.Deserialize<SmallEnumSet<Bird>>("[\"NotABird\"]", stringOptions), Throws.TypeOf<JsonException>());
        Assert.That(() => JsonSerializer.Deserialize<SmallEnumSet<Bird>>("[99]", stringOptions), Throws.TypeOf<JsonException>());
        Assert.That(() => JsonSerializer.Deserialize<SmallEnumSet<Bird>>("[\"99\"]", stringOptions), Throws.TypeOf<JsonException>());
    }

    [TestCase("{}")]
    [TestCase("1")]
    [TestCase("\"BlueJay\"")]
    [TestCase("true")]
    [TestCase("null")]
    [TestCase("[null]")]
    [TestCase("[{}]")]
    [TestCase("[[]]")]
    [TestCase("[\"BlueJay\"]")]
    [TestCase("[0")]
    public void Deserialize_MalformedJsonTokens_ThrowJsonException(string json)
    {
        var options = new JsonSerializerOptions
        {
            Converters = { new SmallEnumSetJsonConverter<Bird>() }
        };

        Assert.That(
            () => JsonSerializer.Deserialize<SmallEnumSet<Bird>>(json, options),
            Throws.TypeOf<JsonException>());
    }

    [Test]
    public void Deserialize_NullableProperty_HandlesNullAndValues()
    {
        var options = new JsonSerializerOptions();
        var envelope = new BirdEnvelope
        {
            Required = [Bird.BlueJay, Bird.Puffin],
            Optional = null
        };

        var json = JsonSerializer.Serialize(envelope, options);
        var roundTripped = JsonSerializer.Deserialize<BirdEnvelope>(json, options);

        Assert.That(roundTripped, Is.Not.Null);
        Assert.That(roundTripped!.Required, Is.EqualTo(envelope.Required));
        Assert.That(roundTripped.Optional, Is.Null);

        envelope.Optional = [Bird.Stork];
        var jsonWithOptional = JsonSerializer.Serialize(envelope, options);
        var roundTrippedWithOptional = JsonSerializer.Deserialize<BirdEnvelope>(jsonWithOptional, options);

        Assert.That(roundTrippedWithOptional, Is.Not.Null);
        Assert.That(roundTrippedWithOptional!.Optional, Is.EqualTo(SmallEnumSet.Of(Bird.Stork)));
    }

    [Test]
    public void SourceGeneratedContext_NumericFormat_RoundTripsWithoutRegisteringEnumType()
    {
        SmallEnumSet<Bird> set = [Bird.BlueJay, Bird.Chicken];
        var json = JsonSerializer.Serialize(set, NumericBirdJsonContext.Default.SmallEnumSetBird);
        Assert.That(json, Is.EqualTo("[0,3]"));

        var roundTripped = JsonSerializer.Deserialize(json, NumericBirdJsonContext.Default.SmallEnumSetBird);
        Assert.That(roundTripped, Is.EqualTo(set));

        var envelope = new BirdEnvelope
        {
            Required = set,
            Optional = [Bird.Stork]
        };
        var envelopeJson = JsonSerializer.Serialize(envelope, NumericBirdJsonContext.Default.BirdEnvelope);
        var roundTrippedEnvelope = JsonSerializer.Deserialize(envelopeJson, NumericBirdJsonContext.Default.BirdEnvelope);

        Assert.That(roundTrippedEnvelope, Is.Not.Null);
        Assert.That(roundTrippedEnvelope!.Required, Is.EqualTo(set));
        Assert.That(roundTrippedEnvelope.Optional, Is.EqualTo(SmallEnumSet.Of(Bird.Stork)));
    }

    [Test]
    public void SourceGeneratedContext_UseStringEnumConverter_RoundTrips()
    {
        SmallEnumSet<Bird> set = [Bird.BlueJay, Bird.Stork];
        var json = JsonSerializer.Serialize(set, StringBirdJsonContext.Default.SmallEnumSetBird);
        Assert.That(json, Is.EqualTo("[\"BlueJay\",\"Stork\"]"));

        var roundTripped = JsonSerializer.Deserialize(json, StringBirdJsonContext.Default.SmallEnumSetBird);
        Assert.That(roundTripped, Is.EqualTo(set));

        Assert.That(
            () => JsonSerializer.Deserialize("[\"Unknown\"]", StringBirdJsonContext.Default.SmallEnumSetBird),
            Throws.TypeOf<JsonException>());
        Assert.That(
            () => JsonSerializer.Deserialize("[99]", StringBirdJsonContext.Default.SmallEnumSetBird),
            Throws.TypeOf<JsonException>());
    }

    [Test]
    public void SourceGeneratedContext_ExplicitStringEnumConverter_RoundTripsWithoutRegisteringEnumType()
    {
        SmallEnumSet<Bird> set = [Bird.Stork, Bird.Chicken];
        var json = JsonSerializer.Serialize(set, ExplicitStringConverterBirdJsonContext.Default.SmallEnumSetBird);
        Assert.That(json, Is.EqualTo("[\"Stork\",\"Chicken\"]"));

        var roundTripped = JsonSerializer.Deserialize(json, ExplicitStringConverterBirdJsonContext.Default.SmallEnumSetBird);
        Assert.That(roundTripped, Is.EqualTo(set));
    }

    [Test]
    public void LargeEnum_ThrowsNotSupportedException()
    {
        var options = new JsonSerializerOptions
        {
            Converters = { new SmallEnumSetJsonConverter<EnumSetTests.LargeEnum>() }
        };

        Assert.That(
            () => JsonSerializer.Serialize(default(SmallEnumSet<EnumSetTests.LargeEnum>), options),
            Throws.TypeOf<NotSupportedException>());

        Assert.That(
            () => JsonSerializer.Deserialize<SmallEnumSet<EnumSetTests.LargeEnum>>("[]", options),
            Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void DirectReadAndWrite_ValidateArgumentsAndFallbackPaths()
    {
        var converter = new SmallEnumSetJsonConverter<Bird>();
        var options = new JsonSerializerOptions();

        Assert.That(() =>
        {
            var reader = new Utf8JsonReader("[]"u8);
            reader.Read();
            converter.Read(ref reader, typeof(SmallEnumSet<Bird>), null!);
        }, Throws.ArgumentNullException);

        using var stream = new MemoryStream();
        using var writer = new Utf8JsonWriter(stream);
        Assert.That(() => converter.Write(null!, SmallEnumSet<Bird>.Empty, options), Throws.ArgumentNullException);
        Assert.That(() => converter.Write(writer, SmallEnumSet<Bird>.Empty, null!), Throws.ArgumentNullException);

        // Numeric fallback rejects non-number and out-of-range tokens.
        Assert.That(() =>
        {
            var reader = new Utf8JsonReader("[\"BlueJay\"]"u8);
            reader.Read();
            converter.Read(ref reader, typeof(SmallEnumSet<Bird>), options);
        }, Throws.TypeOf<JsonException>());

        Assert.That(() =>
        {
            var reader = new Utf8JsonReader("[999999999999999999999]"u8);
            reader.Read();
            converter.Read(ref reader, typeof(SmallEnumSet<Bird>), options);
        }, Throws.TypeOf<JsonException>());

        // Direct fallback inspects options.Converters for JsonConverterFactory (e.g. JsonStringEnumConverter).
        var factoryOptions = new JsonSerializerOptions
        {
            Converters = { new JsonStringEnumConverter() }
        };
        var factoryReader = new Utf8JsonReader("[\"Stork\"]"u8);
        Assert.That(factoryReader.Read(), Is.True);
        var fromFactory = converter.Read(ref factoryReader, typeof(SmallEnumSet<Bird>), factoryOptions);
        Assert.That(fromFactory, Is.EqualTo(SmallEnumSet.Of(Bird.Stork)));
    }
}
