using Spectre.Console;

namespace MemorySearcher;

public class ProcessManager
{
    private const int SIGKILL = 9;
    private const int SIGSTOP = 19;
    private const int SIGCONT = 18;

    public bool PauseProcess(int pid)
    {
        try
        {
            var result = NativeMethods.kill(pid, SIGSTOP);
            return result == 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Failed to pause process: {ex.Message}[/]");
            return false;
        }
    }

    public bool ResumeProcess(int pid)
    {
        try
        {
            var result = NativeMethods.kill(pid, SIGCONT);
            return result == 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Failed to resume process: {ex.Message}[/]");
            return false;
        }
    }

    public bool KillProcess(int pid)
    {
        try
        {
            var result = NativeMethods.kill(pid, SIGKILL);
            return result == 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Failed to kill process: {ex.Message}[/]");
            return false;
        }
    }
}