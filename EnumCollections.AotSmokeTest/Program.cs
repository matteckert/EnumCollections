using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using EnumCollections;

namespace EnumCollections.AotSmokeTest;

internal static class Program
{
    private static int Main()
    {
        ExerciseAllCollections(
            ContiguousEnum.Zero,
            ContiguousEnum.One,
            ContiguousEnum.Two,
            ContiguousEnum.Four,
            expectedTotalCount: 5,
            undefinedValue: (ContiguousEnum)99);

        ExerciseAllCollections(
            BoundedSparseEnum.Ten,
            BoundedSparseEnum.TwentyFive,
            BoundedSparseEnum.Hundred,
            BoundedSparseEnum.ThreeHundred,
            expectedTotalCount: 4,
            undefinedValue: (BoundedSparseEnum)50);

        ExerciseAllCollections(
            DictionaryBackedEnum.Zero,
            DictionaryBackedEnum.Thousand,
            DictionaryBackedEnum.FiftyThousand,
            DictionaryBackedEnum.HundredThousand,
            expectedTotalCount: 4,
            undefinedValue: (DictionaryBackedEnum)42);

        ExerciseAllCollections(
            SignedSByteEnum.NegHundred,
            SignedSByteEnum.NegOne,
            SignedSByteEnum.Zero,
            SignedSByteEnum.PosHundred,
            expectedTotalCount: 5,
            undefinedValue: (SignedSByteEnum)50);

        ExerciseAllCollections(
            SignedInt64Enum.Min,
            SignedInt64Enum.Negative,
            SignedInt64Enum.Zero,
            SignedInt64Enum.Max,
            expectedTotalCount: 5,
            undefinedValue: (SignedInt64Enum)123);

        ExerciseAllCollections(
            UnsignedByteEnum.Zero,
            UnsignedByteEnum.Five,
            UnsignedByteEnum.Ten,
            UnsignedByteEnum.TwoHundred,
            expectedTotalCount: 4,
            undefinedValue: (UnsignedByteEnum)77);

        ExerciseAllCollections(
            UnsignedUInt64Enum.Zero,
            UnsignedUInt64Enum.One,
            UnsignedUInt64Enum.Kilobyte,
            UnsignedUInt64Enum.Max,
            expectedTotalCount: 4,
            undefinedValue: (UnsignedUInt64Enum)999UL);

        ExerciseLargeEnum();
        ExerciseSmallEnumSetJson();

        Console.WriteLine("NativeAOT smoke test passed.");
        return 0;
    }

    private static void ExerciseAllCollections<T>(
        T first,
        T second,
        T third,
        T last,
        int expectedTotalCount,
        T undefinedValue)
        where T : struct, Enum
    {
        ExerciseEnumSetAndReadOnly(first, second, third, last, expectedTotalCount, undefinedValue);
        ExerciseSmallEnumSet(first, second, third, last, expectedTotalCount, undefinedValue);
        ExerciseEnumMapAndReadOnly(first, second, third, last, undefinedValue);
    }

    private static void ExerciseLargeEnum()
    {
        ExerciseEnumSetAndReadOnly(
            LargeEnum.V00,
            LargeEnum.V31,
            LargeEnum.V64,
            LargeEnum.V69,
            expectedTotalCount: 70,
            undefinedValue: (LargeEnum)999);

        ExerciseEnumMapAndReadOnly(
            LargeEnum.V00,
            LargeEnum.V31,
            LargeEnum.V64,
            LargeEnum.V69,
            undefinedValue: (LargeEnum)999);

        var threw = false;
        try
        {
            _ = SmallEnumSet.Of(LargeEnum.V00);
        }
        catch (NotSupportedException)
        {
            threw = true;
        }

        Assert(threw, "SmallEnumSet<LargeEnum> should throw NotSupportedException for enums with > 64 values.");
    }

    private static void ExerciseEnumSetAndReadOnly<T>(
        T first,
        T second,
        T third,
        T last,
        int expectedTotalCount,
        T undefinedValue)
        where T : struct, Enum
    {
        var typeName = typeof(T).Name;

        var empty = EnumSet.NoneOf<T>();
        Assert(empty.Count == 0, $"{typeName}: NoneOf should be empty.");
        Assert(empty.ToString() == "[]", $"{typeName}: empty EnumSet.ToString() mismatch.");
        Assert(empty.AsReadOnly().ToString() == "[]", $"{typeName}: empty ReadOnlyEnumSet.ToString() mismatch.");
        Assert(!empty.Contains(undefinedValue), $"{typeName}: undefined value should not be contained.");

        var all = EnumSet.AllOf<T>();
        Assert(all.Count == expectedTotalCount, $"{typeName}: AllOf count mismatch.");

        EnumSet<T> set = [first, third];
        Assert(set.Count == 2, $"{typeName}: collection expression count mismatch.");
        Assert(set.Contains(first) && set.Contains(third), $"{typeName}: expected elements missing.");
        Assert(!set.Contains(second), $"{typeName}: unexpected element present.");
        Assert(set.ToString() == $"[{first}, {third}]", $"{typeName}: EnumSet.ToString() mismatch.");

        var readOnly = set.AsReadOnly();
        Assert(readOnly.Count == 2, $"{typeName}: ReadOnlyEnumSet initial count mismatch.");
        Assert(readOnly.Contains(first), $"{typeName}: ReadOnlyEnumSet should contain first.");
        Assert(readOnly.ToString() == $"[{first}, {third}]", $"{typeName}: ReadOnlyEnumSet.ToString() mismatch.");

        Assert(set.Add(second), $"{typeName}: Add(second) should return true.");
        Assert(!set.Add(second), $"{typeName}: duplicate Add(second) should return false.");
        Assert(readOnly.Count == 3 && readOnly.Contains(second), $"{typeName}: ReadOnlyEnumSet live view failed.");
        Assert(readOnly.ToString() == $"[{first}, {second}, {third}]", $"{typeName}: ReadOnlyEnumSet.ToString() after Add mismatch.");

        var range = EnumSet.Range(first, third);
        Assert(range.IsSupersetOf(set), $"{typeName}: Range should be superset of set.");
        Assert(readOnly.IsSubsetOf(range), $"{typeName}: ReadOnlyEnumSet should be subset of range.");

        var complement = EnumSet.ComplementOf(set);
        Assert(complement.Count == expectedTotalCount - set.Count, $"{typeName}: ComplementOf count mismatch.");
        Assert(!complement.Overlaps(set), $"{typeName}: ComplementOf should not overlap set.");

        var union = EnumSet.Of(first, second);
        union.UnionWith(complement);
        Assert(union.Contains(last), $"{typeName}: UnionWith should contain last.");

        var intersected = EnumSet.Of(first, second, third);
        intersected.IntersectWith(readOnly);
        Assert(intersected.SetEquals(set), $"{typeName}: IntersectWith result mismatch.");

        intersected.ExceptWith(EnumSet.Of(second));
        Assert(intersected.Count == 2 && !intersected.Contains(second), $"{typeName}: ExceptWith failed.");

        intersected.SymmetricExceptWith(EnumSet.Of(third, last));
        Assert(intersected.SetEquals(EnumSet.Of(first, last)), $"{typeName}: SymmetricExceptWith failed.");

        var copied = new T[readOnly.Count];
        readOnly.CopyTo(copied, 0);
        Assert(EqualityComparer<T>.Default.Equals(copied[0], first), $"{typeName}: CopyTo ordering mismatch.");
        Assert(EqualityComparer<T>.Default.Equals(copied[1], second), $"{typeName}: CopyTo ordering mismatch.");
        Assert(EqualityComparer<T>.Default.Equals(copied[2], third), $"{typeName}: CopyTo ordering mismatch.");

        var enumeratedCount = 0;
        foreach (var item in readOnly)
        {
            Assert(set.Contains(item), $"{typeName}: enumerated item not in set.");
            enumeratedCount++;
        }
        Assert(enumeratedCount == set.Count, $"{typeName}: enumeration count mismatch.");

        Assert(set.Remove(second), $"{typeName}: Remove(second) should return true.");
        Assert(readOnly.Count == 2, $"{typeName}: ReadOnlyEnumSet should reflect removal.");

        var readOnlyThrew = false;
        try
        {
            ((ISet<T>)readOnly).Add(last);
        }
        catch (NotSupportedException)
        {
            readOnlyThrew = true;
        }
        Assert(readOnlyThrew, $"{typeName}: ReadOnlyEnumSet.Add should throw NotSupportedException.");
    }

    private static void ExerciseSmallEnumSet<T>(
        T first,
        T second,
        T third,
        T last,
        int expectedTotalCount,
        T undefinedValue)
        where T : struct, Enum
    {
        var typeName = typeof(T).Name;

        var empty = SmallEnumSet.NoneOf<T>();
        Assert(empty.Count == 0, $"{typeName}: SmallEnumSet.NoneOf should be empty.");
        Assert(empty.ToString() == "[]", $"{typeName}: empty SmallEnumSet.ToString() mismatch.");
        Assert(!empty.Contains(undefinedValue), $"{typeName}: SmallEnumSet should not contain undefined value.");

        var all = SmallEnumSet.AllOf<T>();
        Assert(all.Count == expectedTotalCount, $"{typeName}: SmallEnumSet.AllOf count mismatch.");

        SmallEnumSet<T> set = [first, third];
        var withSecond = set.Add(second);
        Assert(set.Count == 2 && withSecond.Count == 3, $"{typeName}: SmallEnumSet immutability failed.");
        Assert(set.ToString() == $"[{first}, {third}]", $"{typeName}: SmallEnumSet.ToString() mismatch.");
        Assert(withSecond.ToString() == $"[{first}, {second}, {third}]", $"{typeName}: SmallEnumSet.ToString() after Add mismatch.");

        var range = SmallEnumSet.Range(first, third);
        Assert(withSecond.IsSubsetOf(range), $"{typeName}: SmallEnumSet.IsSubsetOf failed.");

        var complement = SmallEnumSet.ComplementOf(withSecond);
        Assert(complement.Count == expectedTotalCount - withSecond.Count, $"{typeName}: SmallEnumSet.ComplementOf failed.");
        Assert(!complement.Overlaps(withSecond), $"{typeName}: SmallEnumSet.Overlaps failed.");

        var union = withSecond.Union(SmallEnumSet.Of(last));
        Assert(union.Contains(last), $"{typeName}: SmallEnumSet.Union failed.");

        var intersected = union.Intersect(SmallEnumSet.Of(first, last));
        Assert(intersected.SetEquals(SmallEnumSet.Of(first, last)), $"{typeName}: SmallEnumSet.Intersect failed.");

        var excepted = union.Except(SmallEnumSet.Of(second));
        Assert(!excepted.Contains(second), $"{typeName}: SmallEnumSet.Except failed.");

        var symExcept = SmallEnumSet.Of(first, second).SymmetricExcept(SmallEnumSet.Of(second, last));
        Assert(symExcept.SetEquals(SmallEnumSet.Of(first, last)), $"{typeName}: SmallEnumSet.SymmetricExcept failed.");

        var roundTrip = EnumSet.Of(first, last).ToSmallEnumSet();
        Assert(roundTrip.Equals(symExcept), $"{typeName}: EnumSet.ToSmallEnumSet failed.");

        var enumeratedCount = 0;
        foreach (var item in withSecond)
        {
            Assert(withSecond.Contains(item), $"{typeName}: SmallEnumSet enumerated item missing.");
            enumeratedCount++;
        }
        Assert(enumeratedCount == withSecond.Count, $"{typeName}: SmallEnumSet enumeration count mismatch.");
    }

    private static void ExerciseEnumMapAndReadOnly<T>(
        T first,
        T second,
        T third,
        T last,
        T undefinedValue)
        where T : struct, Enum
    {
        var typeName = typeof(T).Name;

        var map = new EnumMap<T, string>
        {
            [first] = "first"
        };
        map.Add(third, "third");

        var readOnly = map.AsReadOnly();
        Assert(readOnly.Count == 2, $"{typeName}: ReadOnlyEnumMap initial count mismatch.");
        Assert(readOnly[first] == "first", $"{typeName}: ReadOnlyEnumMap indexer mismatch.");
        Assert(readOnly.TryGetValue(third, out var thirdVal) && thirdVal == "third", $"{typeName}: TryGetValue failed.");
        Assert(!readOnly.ContainsKey(undefinedValue), $"{typeName}: undefined key should not exist.");
        Assert(readOnly.ContainsValue("first"), $"{typeName}: ContainsValue failed.");

        map[second] = "second";
        map[last] = "last";
        Assert(readOnly.Count == 4 && readOnly.ContainsKey(second), $"{typeName}: ReadOnlyEnumMap live view failed.");

        var keySet = readOnly.ToKeySet();
        Assert(keySet.SetEquals(EnumSet.Of(first, second, third, last)), $"{typeName}: ToKeySet mismatch.");

        Assert(readOnly.Keys.Count == 4 && readOnly.Keys.Contains(first), $"{typeName}: ReadOnlyEnumMap.Keys mismatch.");
        Assert(readOnly.Values.Count == 4 && readOnly.Values.Contains("first"), $"{typeName}: ReadOnlyEnumMap.Values mismatch.");

        var entryCount = 0;
        foreach (var kvp in readOnly)
        {
            Assert(map.ContainsKey(kvp.Key) && map[kvp.Key] == kvp.Value, $"{typeName}: EnumMap enumeration mismatch.");
            entryCount++;
        }
        Assert(entryCount == 4, $"{typeName}: EnumMap entry count mismatch.");

        var valueTypeMap = new EnumMap<T, int>
        {
            [first] = 1,
            [last] = 2
        };
        var copy = new EnumMap<T, int>(valueTypeMap);
        Assert(copy.Count == 2 && copy[first] == 1 && copy[last] == 2, $"{typeName}: EnumMap<T, int> copy failed.");

        ref var existingValRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(valueTypeMap, first);
        Assert(!Unsafe.IsNullRef(ref existingValRef) && existingValRef == 1, $"{typeName}: GetValueRefOrNullRef present failed.");
        existingValRef += 9;
        Assert(valueTypeMap[first] == 10, $"{typeName}: GetValueRefOrNullRef in-place mutation failed.");

        ref var absentValRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(valueTypeMap, second);
        Assert(Unsafe.IsNullRef(ref absentValRef), $"{typeName}: GetValueRefOrNullRef absent failed.");

        ref var undefinedValRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(valueTypeMap, undefinedValue);
        Assert(Unsafe.IsNullRef(ref undefinedValRef), $"{typeName}: GetValueRefOrNullRef undefined failed.");

        ref var addedValRef = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(valueTypeMap, second, out var existedSecond);
        Assert(!existedSecond && addedValRef == 0, $"{typeName}: GetValueRefOrAddDefault insert failed.");
        addedValRef = 42;
        Assert(valueTypeMap[second] == 42, $"{typeName}: GetValueRefOrAddDefault mutation failed.");

        ref var existingSecondRef = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(valueTypeMap, second, out var existedSecondAgain);
        Assert(existedSecondAgain && existingSecondRef == 42, $"{typeName}: GetValueRefOrAddDefault existing failed.");

        Assert(valueTypeMap.Remove(second), $"{typeName}: valueTypeMap.Remove failed.");
        ref var readdedValRef = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(valueTypeMap, second, out var existedAfterRemove);
        Assert(!existedAfterRemove && readdedValRef == 0, $"{typeName}: GetValueRefOrAddDefault reset after Remove failed.");

        Assert(map.Remove(second), $"{typeName}: EnumMap.Remove failed.");
        Assert(readOnly.Count == 3 && !readOnly.ContainsKey(second), $"{typeName}: ReadOnlyEnumMap should reflect removal.");

        var readOnlyThrew = false;
        try
        {
            ((IDictionary<T, string>)readOnly)[second] = "nope";
        }
        catch (NotSupportedException)
        {
            readOnlyThrew = true;
        }
        Assert(readOnlyThrew, $"{typeName}: ReadOnlyEnumMap indexer set should throw NotSupportedException.");
    }

    private static void ExerciseSmallEnumSetJson()
    {
        SmallEnumSet<ContiguousEnum> set = [ContiguousEnum.Zero, ContiguousEnum.Two, ContiguousEnum.Four];

        var numericJson = JsonSerializer.Serialize(set, AotNumericJsonContext.Default.SmallEnumSetContiguousEnum);
        Assert(numericJson == "[0,2,4]", $"Unexpected numeric JSON: {numericJson}");
        var fromNumeric = JsonSerializer.Deserialize(numericJson, AotNumericJsonContext.Default.SmallEnumSetContiguousEnum);
        Assert(fromNumeric.Equals(set), "Numeric JSON round-trip mismatch.");

        var emptyJson = JsonSerializer.Serialize(SmallEnumSet<ContiguousEnum>.Empty, AotNumericJsonContext.Default.SmallEnumSetContiguousEnum);
        Assert(emptyJson == "[]", $"Unexpected empty JSON: {emptyJson}");
        var fromEmpty = JsonSerializer.Deserialize(emptyJson, AotNumericJsonContext.Default.SmallEnumSetContiguousEnum);
        Assert(fromEmpty.IsEmpty, "Empty JSON round-trip should be empty.");

        var stringJson = JsonSerializer.Serialize(set, AotStringJsonContext.Default.SmallEnumSetContiguousEnum);
        Assert(stringJson == "[\"Zero\",\"Two\",\"Four\"]", $"Unexpected string JSON: {stringJson}");
        var fromString = JsonSerializer.Deserialize(stringJson, AotStringJsonContext.Default.SmallEnumSetContiguousEnum);
        Assert(fromString.Equals(set), "String JSON round-trip mismatch.");

        var dto = new AotJsonPayload { Values = set };
        var dtoJson = JsonSerializer.Serialize(dto, AotStringJsonContext.Default.AotJsonPayload);
        var fromDto = JsonSerializer.Deserialize(dtoJson, AotStringJsonContext.Default.AotJsonPayload);
        Assert(fromDto is not null && fromDto.Values.Equals(set), "DTO JSON round-trip mismatch.");

        var invalidThrew = false;
        try
        {
            _ = JsonSerializer.Deserialize("[99]", AotNumericJsonContext.Default.SmallEnumSetContiguousEnum);
        }
        catch (JsonException)
        {
            invalidThrew = true;
        }
        Assert(invalidThrew, "Deserializing undefined enum value should throw JsonException.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"AOT smoke test assertion failed: {message}");
    }
}

internal enum ContiguousEnum
{
    Zero = 0,
    One = 1,
    Two = 2,
    Three = 3,
    Four = 4
}

internal enum BoundedSparseEnum
{
    Ten = 10,
    TwentyFive = 25,
    Hundred = 100,
    ThreeHundred = 300
}

internal enum DictionaryBackedEnum
{
    Zero = 0,
    Thousand = 1_000,
    FiftyThousand = 50_000,
    HundredThousand = 100_000
}

internal enum SignedSByteEnum : sbyte
{
    NegHundred = -100,
    NegOne = -1,
    Zero = 0,
    PosOne = 1,
    PosHundred = 100
}

internal enum SignedInt64Enum : long
{
    Min = long.MinValue,
    Negative = -42,
    Zero = 0,
    Positive = 42,
    Max = long.MaxValue
}

internal enum UnsignedByteEnum : byte
{
    Zero = 0,
    Five = 5,
    Ten = 10,
    TwoHundred = 200
}

internal enum UnsignedUInt64Enum : ulong
{
    Zero = 0UL,
    One = 1UL,
    Kilobyte = 1024UL,
    Max = ulong.MaxValue
}

internal enum LargeEnum
{
    V00, V01, V02, V03, V04, V05, V06, V07, V08, V09,
    V10, V11, V12, V13, V14, V15, V16, V17, V18, V19,
    V20, V21, V22, V23, V24, V25, V26, V27, V28, V29,
    V30, V31, V32, V33, V34, V35, V36, V37, V38, V39,
    V40, V41, V42, V43, V44, V45, V46, V47, V48, V49,
    V50, V51, V52, V53, V54, V55, V56, V57, V58, V59,
    V60, V61, V62, V63, V64, V65, V66, V67, V68, V69
}

internal sealed class AotJsonPayload
{
    [JsonConverter(typeof(SmallEnumSetJsonConverter<ContiguousEnum>))]
    public SmallEnumSet<ContiguousEnum> Values { get; set; }
}

[JsonSourceGenerationOptions(Converters = [typeof(SmallEnumSetJsonConverter<ContiguousEnum>)])]
[JsonSerializable(typeof(SmallEnumSet<ContiguousEnum>))]
internal partial class AotNumericJsonContext : JsonSerializerContext;

[JsonSourceGenerationOptions(
    UseStringEnumConverter = true,
    Converters = [typeof(SmallEnumSetJsonConverter<ContiguousEnum>)])]
[JsonSerializable(typeof(SmallEnumSet<ContiguousEnum>))]
[JsonSerializable(typeof(ContiguousEnum))]
[JsonSerializable(typeof(AotJsonPayload))]
internal partial class AotStringJsonContext : JsonSerializerContext;
