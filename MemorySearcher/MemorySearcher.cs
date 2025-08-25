using Spectre.Console;

namespace MemorySearcher;

public class MemorySearcher
{
    private readonly int _processId;

    public MemorySearcher(int processId)
    {
        _processId = processId;
    }

    public List<MemoryRegion> GetMemoryRegions()
    {
        var regions = new List<MemoryRegion>();
        var mapsPath = $"/proc/{_processId}/maps";
        
        if (!File.Exists(mapsPath)) 
            return regions;

        try
        {
            foreach (var line in File.ReadLines(mapsPath))
            {
                if (TryParseMapLine(line, out var region))
                {
                    regions.Add(region);
                }
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Failed to read memory maps: {ex.Message}[/]");
        }

        return regions;
    }

    public List<SearchResult> Search(DataType dataType, object value)
    {
        var results = new List<SearchResult>();
        var regions = GetReadableRegions();
        
        using var memory = OpenMemoryStream();
        if (memory == null)
        {
            AnsiConsole.MarkupLine("[red]Failed to open memory stream[/]");
            return results;
        }

        var totalRegions = regions.Count;
        var processedRegions = 0;

        foreach (var region in regions)
        {
            try
            {
                var regionResults = SearchInRegion(memory, region, dataType, value);
                results.AddRange(regionResults);
                
                processedRegions++;
                if (processedRegions % 10 == 0)
                {
                    AnsiConsole.MarkupLine($"[grey]Processed {processedRegions}/{totalRegions} regions, found {results.Count} matches so far[/]");
                }
            }
            catch (Exception ex)
            {
                // Continue searching other regions
                continue;
            }
        }

        return results;
    }

    public List<SearchResult> FilterResults(List<SearchResult> existingResults, DataType dataType, object value)
    {
        var filtered = new List<SearchResult>();
        
        using var memory = OpenMemoryStream();
        if (memory == null)
            return filtered;

        foreach (var result in existingResults)
        {
            try
            {
                var currentValue = ReadValueAtAddress(memory, result.Address, dataType);
                if (currentValue != null && currentValue.Equals(value))
                {
                    filtered.Add(new SearchResult { Address = result.Address, Value = currentValue });
                }
            }
            catch
            {
                // Skip this address if we can't read it
                continue;
            }
        }

        return filtered;
    }

    private List<MemoryRegion> GetReadableRegions()
    {
        return GetMemoryRegions()
            .Where(r => r.Permissions.Contains('r'))
            .ToList();
    }

    private FileStream? OpenMemoryStream()
    {
        var memPath = $"/proc/{_processId}/mem";
        if (!File.Exists(memPath)) 
            return null;

        try
        {
            return new FileStream(memPath, FileMode.Open, FileAccess.ReadWrite);
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Failed to open memory: {ex.Message}[/]");
            return null;
        }
    }

    private List<SearchResult> SearchInRegion(FileStream memory, MemoryRegion region, DataType dataType, object value)
    {
        var results = new List<SearchResult>();
        var dataSize = DataTypeHelper.GetDataSize(dataType);
        
        if (region.Size > int.MaxValue || region.Size < dataSize)
            return results;

        memory.Seek(region.StartAddress, SeekOrigin.Begin);
        
        var buffer = new byte[region.Size];
        var bytesRead = memory.Read(buffer, 0, (int)region.Size);
        
        if (bytesRead < dataSize)
            return results;

        for (long offset = 0; offset <= bytesRead - dataSize; offset += GetSearchAlignment(dataType))
        {
            try
            {
                var foundValue = DataTypeHelper.ReadValue(buffer, (int)offset, dataType);
                if (foundValue != null && foundValue.Equals(value))
                {
                    var address = region.StartAddress + offset;
                    results.Add(new SearchResult { Address = address, Value = foundValue });
                }
            }
            catch
            {
                // Continue searching
                continue;
            }
        }

        return results;
    }

    private object? ReadValueAtAddress(FileStream memory, long address, DataType dataType)
    {
        var dataSize = DataTypeHelper.GetDataSize(dataType);
        var buffer = new byte[dataSize];
        
        memory.Seek(address, SeekOrigin.Begin);
        var bytesRead = memory.Read(buffer, 0, dataSize);
        
        if (bytesRead != dataSize)
            return null;

        return DataTypeHelper.ReadValue(buffer, 0, dataType);
    }
    
    public List<SearchResult> ReadCurrentValues(List<long> addresses, DataType dataType)
    {
        var results = new List<SearchResult>();
    
        using var memory = OpenMemoryStream();
        if (memory == null)
            return results;

        foreach (var address in addresses)
        {
            try
            {
                var currentValue = ReadValueAtAddress(memory, address, dataType);
                results.Add(new SearchResult { Address = address, Value = currentValue });
            }
            catch
            {
                // Add entry with null value to indicate read failure
                results.Add(new SearchResult { Address = address, Value = null });
            }
        }

        return results;
    }

    private static int GetSearchAlignment(DataType dataType)
    {
        // For performance, align searches to data type boundaries
        return dataType switch
        {
            DataType.Int8 or DataType.UInt8 => 1,
            DataType.Int16 or DataType.UInt16 => 2,
            DataType.Int32 or DataType.UInt32 or DataType.Float => 4,
            DataType.Int64 or DataType.UInt64 or DataType.Double => 8,
            _ => 1
        };
    }

    private static bool TryParseMapLine(string line, out MemoryRegion region)
    {
        region = default;
        
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) 
            return false;

        var addressRange = parts[0];
        var permissions = parts[1];
        var path = parts.Length > 5 ? parts[5] : null;

        var addresses = addressRange.Split('-');
        if (addresses.Length != 2) 
            return false;

        if (!long.TryParse(addresses[0], System.Globalization.NumberStyles.HexNumber, null, out long start) ||
            !long.TryParse(addresses[1], System.Globalization.NumberStyles.HexNumber, null, out long end))
        {
            return false;
        }

        region = new MemoryRegion
        {
            StartAddress = start,
            EndAddress = end,
            Permissions = permissions,
            Path = path
        };

        return true;
    }
}
