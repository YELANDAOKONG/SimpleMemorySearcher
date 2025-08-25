using System.Globalization;

namespace MemorySearcher;

public enum DataType
{
    Unknown,
    Int8,
    UInt8,
    Int16,
    UInt16,
    Int32,
    UInt32,
    Int64,
    UInt64,
    Float,
    Double
}

public static class DataTypeHelper
{
    public static DataType ParseDataType(string typeStr)
    {
        return typeStr.ToLowerInvariant() switch
        {
            "int8" or "sbyte" => DataType.Int8,
            "uint8" or "byte" => DataType.UInt8,
            "int16" or "short" => DataType.Int16,
            "uint16" or "ushort" => DataType.UInt16,
            "int32" or "int" => DataType.Int32,
            "uint32" or "uint" => DataType.UInt32,
            "int64" or "long" => DataType.Int64,
            "uint64" or "ulong" => DataType.UInt64,
            "float" => DataType.Float,
            "double" => DataType.Double,
            _ => DataType.Unknown
        };
    }

    public static int GetDataSize(DataType dataType)
    {
        return dataType switch
        {
            DataType.Int8 or DataType.UInt8 => 1,
            DataType.Int16 or DataType.UInt16 => 2,
            DataType.Int32 or DataType.UInt32 or DataType.Float => 4,
            DataType.Int64 or DataType.UInt64 or DataType.Double => 8,
            _ => 4
        };
    }

    public static bool TryParseValue(DataType dataType, string valueStr, out object? value)
    {
        value = null;

        return dataType switch
        {
            DataType.Int8 => sbyte.TryParse(valueStr, out var v8) && (value = v8) != null,
            DataType.UInt8 => byte.TryParse(valueStr, out var vu8) && (value = vu8) != null,
            DataType.Int16 => short.TryParse(valueStr, out var v16) && (value = v16) != null,
            DataType.UInt16 => ushort.TryParse(valueStr, out var vu16) && (value = vu16) != null,
            DataType.Int32 => int.TryParse(valueStr, out var v32) && (value = v32) != null,
            DataType.UInt32 => uint.TryParse(valueStr, out var vu32) && (value = vu32) != null,
            DataType.Int64 => long.TryParse(valueStr, out var v64) && (value = v64) != null,
            DataType.UInt64 => ulong.TryParse(valueStr, out var vu64) && (value = vu64) != null,
            DataType.Float => float.TryParse(valueStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var vf) && (value = vf) != null,
            DataType.Double => double.TryParse(valueStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var vd) && (value = vd) != null,
            _ => false
        };
    }

    public static bool TryParseAddress(string addressStr, out long address)
    {
        address = 0;
        
        if (addressStr.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return long.TryParse(addressStr[2..], NumberStyles.HexNumber, null, out address);
        }
        
        return long.TryParse(addressStr, out address);
    }

    public static object? ReadValue(byte[] buffer, int offset, DataType dataType)
    {
        if (offset + GetDataSize(dataType) > buffer.Length)
            return null;

        return dataType switch
        {
            DataType.Int8 => (sbyte)buffer[offset],
            DataType.UInt8 => buffer[offset],
            DataType.Int16 => BitConverter.ToInt16(buffer, offset),
            DataType.UInt16 => BitConverter.ToUInt16(buffer, offset),
            DataType.Int32 => BitConverter.ToInt32(buffer, offset),
            DataType.UInt32 => BitConverter.ToUInt32(buffer, offset),
            DataType.Int64 => BitConverter.ToInt64(buffer, offset),
            DataType.UInt64 => BitConverter.ToUInt64(buffer, offset),
            DataType.Float => BitConverter.ToSingle(buffer, offset),
            DataType.Double => BitConverter.ToDouble(buffer, offset),
            _ => null
        };
    }

    public static byte[]? GetBytes(DataType dataType, object value)
    {
        return dataType switch
        {
            DataType.Int8 => [(byte)(sbyte)value],
            DataType.UInt8 => [(byte)value],
            DataType.Int16 => BitConverter.GetBytes((short)value),
            DataType.UInt16 => BitConverter.GetBytes((ushort)value),
            DataType.Int32 => BitConverter.GetBytes((int)value),
            DataType.UInt32 => BitConverter.GetBytes((uint)value),
            DataType.Int64 => BitConverter.GetBytes((long)value),
            DataType.UInt64 => BitConverter.GetBytes((ulong)value),
            DataType.Float => BitConverter.GetBytes((float)value),
            DataType.Double => BitConverter.GetBytes((double)value),
            _ => null
        };
    }
}
