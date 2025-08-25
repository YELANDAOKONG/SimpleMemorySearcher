namespace MemorySearcher;

public class MemoryDump
{
    public long StartAddress { get; set; }
    public byte[] Data { get; set; } = Array.Empty<byte>();
}