namespace MemorySearcher;

public struct MemoryRegion
{
    public long StartAddress { get; set; }
    public long EndAddress { get; set; }
    public string Permissions { get; set; }
    public string? Path { get; set; }
    
    public long Size => EndAddress - StartAddress;
}