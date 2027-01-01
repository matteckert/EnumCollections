using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace EnumCollections;

internal enum LookupMode
{
    Empty,
    Contiguous,
    SparseTable,
    Dictionary
}

internal static class EnumMetadata<T> where T : struct, Enum
{
    internal const int MaxSparseTableRange = 512;

    internal static readonly TypeCode UnderlyingTypeCode = Type.GetTypeCode(typeof(T));
    private static readonly ulong MinValue;
    private static readonly ulong ValueCount;
    private static readonly ulong SparseTableLength;

    internal static readonly T[] Values;
    internal static readonly bool IsLarge;
    internal static readonly int BucketCount;
    internal static readonly ulong LastBucketMask;
    internal static readonly LookupMode Mode;
    internal static readonly int[]? SparseTable;
    internal static readonly FrozenDictionary<T, int>? BitPositionMap;

    private static bool IsSigned =>
        UnderlyingTypeCode is TypeCode.SByte or TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64;

    static EnumMetadata()
    {
        var distinct = Enum.GetValues<T>().Distinct();
        Values = IsSigned
            ? distinct.OrderBy(static v => unchecked((long)ToUInt64(v))).ToArray()
            : distinct.OrderBy(static v => ToUInt64(v)).ToArray();

        ValueCount = (ulong)Values.Length;
        IsLarge = Values.Length > 64;
        BucketCount = (Values.Length + 63) >> 6;

        if (Values.Length == 0)
        {
            LastBucketMask = 0UL;
            Mode = LookupMode.Empty;
            return;
        }

        var rem = Values.Length & 63;
        LastBucketMask = rem == 0 ? ulong.MaxValue : (1UL << rem) - 1;

        var minU64 = ToUInt64(Values[0]);
        var maxU64 = ToUInt64(Values[^1]);
        var span = unchecked(maxU64 - minU64);

        if (span == (ulong)(Values.Length - 1))
        {
            MinValue = minU64;
            Mode = LookupMode.Contiguous;
            return;
        }

        if (span <= MaxSparseTableRange)
        {
            MinValue = minU64;
            var table = new int[(int)span + 1];
            Array.Fill(table, -1);
            for (var i = 0; i < Values.Length; i++)
                table[(int)unchecked(ToUInt64(Values[i]) - minU64)] = i;
            SparseTable = table;
            SparseTableLength = (ulong)table.Length;
            Mode = LookupMode.SparseTable;
            return;
        }

        var bitPositionDictionary = new Dictionary<T, int>(Values.Length);
        for (var i = 0; i < Values.Length; i++)
            bitPositionDictionary.TryAdd(Values[i], i);
        BitPositionMap = bitPositionDictionary.ToFrozenDictionary();
        Mode = LookupMode.Dictionary;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryGetBitPosition(T value, out int bitPosition)
    {
        if (Mode == LookupMode.Contiguous)
        {
            var offset = unchecked(ToUInt64(value) - MinValue);
            if (offset < ValueCount)
            {
                bitPosition = (int)offset;
                return true;
            }

            bitPosition = 0;
            return false;
        }

        if (Mode == LookupMode.SparseTable)
        {
            var offset = unchecked(ToUInt64(value) - MinValue);
            if (offset < SparseTableLength)
            {
                var bit = SparseTable![(int)offset];
                if (bit >= 0)
                {
                    bitPosition = bit;
                    return true;
                }
            }

            bitPosition = 0;
            return false;
        }

        if (Mode == LookupMode.Dictionary)
            return BitPositionMap!.TryGetValue(value, out bitPosition);

        bitPosition = 0;
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong ToUInt64(T value)
    {
        if (UnderlyingTypeCode == TypeCode.Int32)
            return unchecked((ulong)(long)Unsafe.As<T, int>(ref value));
        if (UnderlyingTypeCode == TypeCode.Byte)
            return Unsafe.As<T, byte>(ref value);
        if (UnderlyingTypeCode == TypeCode.SByte)
            return unchecked((ulong)(long)Unsafe.As<T, sbyte>(ref value));
        if (UnderlyingTypeCode == TypeCode.Int16)
            return unchecked((ulong)(long)Unsafe.As<T, short>(ref value));
        if (UnderlyingTypeCode == TypeCode.UInt16)
            return Unsafe.As<T, ushort>(ref value);
        if (UnderlyingTypeCode == TypeCode.UInt32)
            return Unsafe.As<T, uint>(ref value);
        if (UnderlyingTypeCode == TypeCode.Int64)
            return unchecked((ulong)Unsafe.As<T, long>(ref value));
        if (UnderlyingTypeCode == TypeCode.UInt64)
            return Unsafe.As<T, ulong>(ref value);

        throw new NotSupportedException($"Unsupported enum underlying type '{typeof(T).GetEnumUnderlyingType()}'.");
    }
}

internal static class EnumNameCache<T> where T : struct, Enum
{
    internal static readonly string[] Names = CreateNames();

    private static string[] CreateNames()
    {
        var values = EnumMetadata<T>.Values;
        var names = new string[values.Length];
        for (var i = 0; i < values.Length; i++)
            names[i] = values[i].ToString();
        return names;
    }
}
