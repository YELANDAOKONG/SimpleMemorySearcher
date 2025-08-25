using Spectre.Console;

namespace MemorySearcher;

public class MemoryWriter
{
    private readonly int _processId;

    public MemoryWriter(int processId)
    {
        _processId = processId;
    }

    public bool WriteMemory(long address, DataType dataType, object value)
    {
        try
        {
            using var memory = OpenMemoryStream();
            if (memory == null)
                return false;

            var bytes = DataTypeHelper.GetBytes(dataType, value);
            if (bytes == null)
                return false;

            memory.Seek(address, SeekOrigin.Begin);
            memory.Write(bytes, 0, bytes.Length);
            memory.Flush();

            return true;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Write failed: {ex.Message}[/]");
            return false;
        }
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
            AnsiConsole.MarkupLine($"[red]Failed to open memory for writing: {ex.Message}[/]");
            return null;
        }
    }
}