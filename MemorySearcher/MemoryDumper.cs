using Spectre.Console;

namespace MemorySearcher;

public class MemoryDumper
{
    private readonly int _processId;

    public MemoryDumper(int processId)
    {
        _processId = processId;
    }

    public MemoryDump? DumpMemory(long address, int size)
    {
        try
        {
            using var memory = OpenMemoryStream();
            if (memory == null)
                return null;

            memory.Seek(address, SeekOrigin.Begin);
            
            var buffer = new byte[size];
            var bytesRead = memory.Read(buffer, 0, size);
            
            if (bytesRead == 0)
                return null;

            // Resize buffer if we read less than requested
            if (bytesRead < size)
            {
                var actualBuffer = new byte[bytesRead];
                Array.Copy(buffer, actualBuffer, bytesRead);
                buffer = actualBuffer;
            }

            return new MemoryDump
            {
                StartAddress = address,
                Data = buffer
            };
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Failed to dump memory: {ex.Message}[/]");
            return null;
        }
    }

    private FileStream? OpenMemoryStream()
    {
        var memPath = $"/proc/{_processId}/mem";
        if (!File.Exists(memPath)) 
            return null;

        try
        {
            return new FileStream(memPath, FileMode.Open, FileAccess.Read);
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Failed to open memory for reading: {ex.Message}[/]");
            return null;
        }
    }
}