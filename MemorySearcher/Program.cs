using Spectre.Console;

namespace MemorySearcher;

public static class Program
{
    public static void Main(string[] args)
    {
        AnsiConsole.Write(
            new FigletText("Memory Searcher")
                .LeftJustified()
                .Color(Color.Cyan1));

        AnsiConsole.MarkupLine("[yellow]Linux Memory Search Tool[/]");
        AnsiConsole.WriteLine();

        if (args.Length == 0)
        {
            AnsiConsole.MarkupLine("[red]Usage: dotnet run <PID>[/]");
            AnsiConsole.MarkupLine("[grey]Example: dotnet run 1234[/]");
            return;
        }

        if (!int.TryParse(args[0], out int pid))
        {
            AnsiConsole.MarkupLine("[red]Invalid PID format[/]");
            return;
        }

        // Verify process exists
        if (!File.Exists($"/proc/{pid}/mem"))
        {
            AnsiConsole.MarkupLine($"[red]Process {pid} not found[/]");
            return;
        }

        var shell = new InteractiveShell(pid);
        shell.Run();
    }
}