using Spectre.Console;

namespace MemorySearcher;

public class InteractiveShell
{
    private readonly int _processId;
    private readonly MemorySearcher _searcher;
    private readonly MemoryWriter _writer;
    private readonly MemoryDumper _dumper;
    private readonly ProcessManager _processManager;
    private SearchResultManager _searchResults;
    private bool _isRunning = true;

    public InteractiveShell(int processId)
    {
        _processId = processId;
        _searcher = new MemorySearcher(processId);
        _writer = new MemoryWriter(processId);
        _dumper = new MemoryDumper(processId);
        _processManager = new ProcessManager();
        _searchResults = new SearchResultManager();
    }

    public void Run()
    {
        AnsiConsole.MarkupLine($"[green]Attached to process {_processId}[/]");
        ShowWelcome();

        while (_isRunning)
        {
            var input = AnsiConsole.Prompt(
                new TextPrompt<string>("[cyan](memory-searcher)[/] ")
                    .AllowEmpty());

            if (string.IsNullOrWhiteSpace(input))
                continue;

            try
            {
                ProcessCommand(input.Trim());
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error: {ex.Message}[/]");
            }
        }
    }

    private void ShowWelcome()
    {
        var panel = new Panel(new Markup(
            "[yellow]Interactive Memory Searcher[/]\n" +
            "Type [cyan]help[/] to see available commands\n" +
            "Type [cyan]quit[/] to exit"))
        {
            Header = new PanelHeader("Welcome"),
            Border = BoxBorder.Rounded
        };
        AnsiConsole.Write(panel);
        AnsiConsole.WriteLine();
    }

    private void ProcessCommand(string input)
    {
        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return;

        var command = parts[0].ToLowerInvariant();

        switch (command)
        {
            case "help":
            case "h":
                ShowHelp();
                break;

            case "search":
            case "s":
                HandleSearch(parts);
                break;

            case "filter":
            case "f":
                HandleFilter(parts);
                break;

            case "list":
            case "l":
                HandleList(parts);
                break;

            case "refresh":
            case "r":
                HandleRefresh(parts);
                break;

            case "dump":
            case "d":
                HandleDump(parts);
                break;

            case "write":
            case "w":
                HandleWrite(parts);
                break;

            case "pause":
                HandlePause();
                break;

            case "resume":
                HandleResume();
                break;

            case "maps":
            case "m":
                HandleMaps();
                break;

            case "clear":
                HandleClear();
                break;

            case "quit":
            case "exit":
            case "q":
                _isRunning = false;
                break;

            default:
                AnsiConsole.MarkupLine($"[red]Unknown command: {Markup.Escape(command)}[/]");
                AnsiConsole.MarkupLine("Type [cyan]help[/] for available commands");
                break;
        }
    }

    private void ShowHelp()
    {
        var table = new Table();
        table.AddColumn("Command");
        table.AddColumn("Description");
        table.AddColumn("Example");

        table.AddRow("[cyan]search <type> <value>[/]", "Search for value", "search int32 1000");
        table.AddRow("[cyan]filter <type> <value>[/]", "Filter existing results", "filter int32 500");
        table.AddRow("[cyan]list [[count]][/]", "Show cached search results", "list 10");
        table.AddRow("[cyan]refresh [[count]][/]", "Show current values from memory", "refresh 10");
        table.AddRow("[cyan]dump <addr> [[size]][/]", "Hex dump memory region", "dump 0x1234 256");
        table.AddRow("[cyan]write <addr> <type> <value>[/]", "Write to memory", "write 0x1234 int32 42");
        table.AddRow("[cyan]pause[/]", "Pause target process", "pause");
        table.AddRow("[cyan]resume[/]", "Resume target process", "resume");
        table.AddRow("[cyan]maps[/]", "Show memory regions", "maps");
        table.AddRow("[cyan]clear[/]", "Clear search results", "clear");
        table.AddRow("[cyan]quit[/]", "Exit program", "quit");

        AnsiConsole.WriteLine();
        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine("[yellow]Supported data types:[/]");
        AnsiConsole.MarkupLine("int8, uint8, int16, uint16, int32, uint32, int64, uint64, float, double");
        AnsiConsole.WriteLine();
    }

    private void HandleSearch(string[] parts)
    {
        if (parts.Length < 3)
        {
            AnsiConsole.MarkupLine("[red]Usage: search <type> <value>[/]");
            return;
        }

        var dataType = DataTypeHelper.ParseDataType(parts[1]);
        if (dataType == DataType.Unknown)
        {
            AnsiConsole.MarkupLine($"[red]Unknown data type: {Markup.Escape(parts[1])}[/]");
            return;
        }

        var valueStr = string.Join(" ", parts.Skip(2));
        if (!DataTypeHelper.TryParseValue(dataType, valueStr, out var value))
        {
            AnsiConsole.MarkupLine($"[red]Invalid value for type {Markup.Escape(dataType.ToString())}: {Markup.Escape(valueStr)}[/]");
            return;
        }

        AnsiConsole.MarkupLine($"[yellow]Searching for {Markup.Escape(dataType.ToString())} value: {Markup.Escape(valueStr)}[/]");

        var results = AnsiConsole.Status()
            .Start("Searching memory...", ctx =>
            {
                ctx.Spinner(Spinner.Known.Star);
                return _searcher.Search(dataType, value);
            });

        _searchResults.SetResults(results, dataType);

        if (results.Count > 0)
        {
            AnsiConsole.MarkupLine($"[green]Found {results.Count} matches[/]");
            ShowResultsSummary(results.Take(5));
        }
        else
        {
            AnsiConsole.MarkupLine("[yellow]No matches found[/]");
        }
    }

    private void HandleFilter(string[] parts)
    {
        if (!_searchResults.HasResults)
        {
            AnsiConsole.MarkupLine("[red]No search results to filter[/]");
            return;
        }

        if (parts.Length < 3)
        {
            AnsiConsole.MarkupLine("[red]Usage: filter <type> <value>[/]");
            return;
        }

        var dataType = DataTypeHelper.ParseDataType(parts[1]);
        if (dataType == DataType.Unknown)
        {
            AnsiConsole.MarkupLine($"[red]Unknown data type: {Markup.Escape(parts[1])}[/]");
            return;
        }

        var valueStr = string.Join(" ", parts.Skip(2));
        if (!DataTypeHelper.TryParseValue(dataType, valueStr, out var value))
        {
            AnsiConsole.MarkupLine($"[red]Invalid value for type {Markup.Escape(dataType.ToString())}: {Markup.Escape(valueStr)}[/]");
            return;
        }

        AnsiConsole.MarkupLine($"[yellow]Filtering results for {Markup.Escape(dataType.ToString())} value: {Markup.Escape(valueStr)}[/]");

        var filtered = AnsiConsole.Status()
            .Start("Filtering results...", ctx =>
            {
                return _searcher.FilterResults(_searchResults.Results, dataType, value);
            });

        _searchResults.SetResults(filtered, dataType);

        if (filtered.Count > 0)
        {
            AnsiConsole.MarkupLine($"[green]Filtered to {filtered.Count} matches[/]");
            ShowResultsSummary(filtered.Take(5));
        }
        else
        {
            AnsiConsole.MarkupLine("[yellow]No matches after filtering[/]");
        }
    }

    private void HandleList(string[] parts)
    {
        if (!_searchResults.HasResults)
        {
            AnsiConsole.MarkupLine("[yellow]No search results available[/]");
            return;
        }

        var count = 20;
        if (parts.Length > 1 && int.TryParse(parts[1], out int requestedCount))
        {
            count = Math.Max(1, Math.Min(1000, requestedCount));
        }

        AnsiConsole.MarkupLine("[grey]Showing cached search results (use 'refresh' to see current values)[/]");
        ShowResultsTable(_searchResults.Results.Take(count), _searchResults.DataType, false);

        if (_searchResults.Results.Count > count)
        {
            AnsiConsole.MarkupLine($"[grey]Showing {count} of {_searchResults.Results.Count} results[/]");
        }
    }

    private void HandleRefresh(string[] parts)
    {
        if (!_searchResults.HasResults)
        {
            AnsiConsole.MarkupLine("[yellow]No search results available[/]");
            return;
        }

        var count = 20;
        if (parts.Length > 1 && int.TryParse(parts[1], out int requestedCount))
        {
            count = Math.Max(1, Math.Min(1000, requestedCount));
        }

        AnsiConsole.MarkupLine("[yellow]Reading current values from memory...[/]");

        var currentResults = AnsiConsole.Status()
            .Start("Refreshing values...", ctx =>
            {
                var addresses = _searchResults.Results.Take(count).Select(r => r.Address).ToList();
                return _searcher.ReadCurrentValues(addresses, _searchResults.DataType);
            });

        ShowResultsTable(currentResults, _searchResults.DataType, true);

        if (_searchResults.Results.Count > count)
        {
            AnsiConsole.MarkupLine($"[grey]Showing {count} of {_searchResults.Results.Count} addresses[/]");
        }
    }

    private void HandleDump(string[] parts)
    {
        if (parts.Length < 2)
        {
            AnsiConsole.MarkupLine("[red]Usage: dump <address> [size][/]");
            AnsiConsole.MarkupLine("[grey]Example: dump 0x400000 256[/]");
            return;
        }

        if (!DataTypeHelper.TryParseAddress(parts[1], out long address))
        {
            AnsiConsole.MarkupLine($"[red]Invalid address format: {Markup.Escape(parts[1])}[/]");
            return;
        }

        var size = 256; // Default size
        if (parts.Length > 2 && int.TryParse(parts[2], out int requestedSize))
        {
            size = Math.Max(1, Math.Min(4096, requestedSize)); // Limit to reasonable size
        }

        AnsiConsole.MarkupLine($"[yellow]Dumping {size} bytes from address 0x{address:X}[/]");
        AnsiConsole.WriteLine();

        var dumpResult = _dumper.DumpMemory(address, size);
        if (dumpResult != null)
        {
            ShowHexDump(dumpResult);
        }
        else
        {
            AnsiConsole.MarkupLine("[red]Failed to read memory at specified address[/]");
        }
    }

    private void HandleWrite(string[] parts)
    {
        if (parts.Length < 4)
        {
            AnsiConsole.MarkupLine("[red]Usage: write <address> <type> <value>[/]");
            return;
        }

        if (!DataTypeHelper.TryParseAddress(parts[1], out long address))
        {
            AnsiConsole.MarkupLine($"[red]Invalid address format: {Markup.Escape(parts[1])}[/]");
            return;
        }

        var dataType = DataTypeHelper.ParseDataType(parts[2]);
        if (dataType == DataType.Unknown)
        {
            AnsiConsole.MarkupLine($"[red]Unknown data type: {Markup.Escape(parts[2])}[/]");
            return;
        }

        var valueStr = string.Join(" ", parts.Skip(3));
        if (!DataTypeHelper.TryParseValue(dataType, valueStr, out var value))
        {
            AnsiConsole.MarkupLine($"[red]Invalid value for type {Markup.Escape(dataType.ToString())}: {Markup.Escape(valueStr)}[/]");
            return;
        }

        if (AnsiConsole.Confirm($"Write {Markup.Escape(dataType.ToString())} value {Markup.Escape(valueStr)} to address 0x{address:X}?"))
        {
            if (_writer.WriteMemory(address, dataType, value))
            {
                AnsiConsole.MarkupLine($"[green]Successfully wrote {Markup.Escape(valueStr)} to 0x{address:X}[/]");
            }
            else
            {
                AnsiConsole.MarkupLine("[red]Write operation failed[/]");
            }
        }
    }

    private void HandlePause()
    {
        if (_processManager.PauseProcess(_processId))
        {
            AnsiConsole.MarkupLine($"[green]Process {_processId} paused[/]");
        }
        else
        {
            AnsiConsole.MarkupLine("[red]Failed to pause process[/]");
        }
    }

    private void HandleResume()
    {
        if (_processManager.ResumeProcess(_processId))
        {
            AnsiConsole.MarkupLine($"[green]Process {_processId} resumed[/]");
        }
        else
        {
            AnsiConsole.MarkupLine("[red]Failed to resume process[/]");
        }
    }

    private void HandleMaps()
    {
        var regions = _searcher.GetMemoryRegions();
        ShowMemoryMaps(regions);
    }

    private void HandleClear()
    {
        _searchResults.Clear();
        AnsiConsole.MarkupLine("[green]Search results cleared[/]");
    }

    private void ShowResultsSummary(IEnumerable<SearchResult> results)
    {
        AnsiConsole.WriteLine();
        foreach (var result in results)
        {
            AnsiConsole.MarkupLine($"[cyan]0x{result.Address:X16}[/]: [white]{result.Value}[/]");
        }
        AnsiConsole.WriteLine();
    }

    private void ShowResultsTable(IEnumerable<SearchResult> results, DataType dataType, bool isRefreshed)
    {
        var table = new Table();
        table.AddColumn("Address");
        table.AddColumn("Value");
        table.AddColumn("Type");
        if (isRefreshed)
        {
            table.AddColumn("Status");
        }

        foreach (var result in results)
        {
            var row = new List<string>
            {
                $"[cyan]0x{result.Address:X16}[/]",
                result.Value != null ? $"[white]{Markup.Escape(result.Value.ToString() ?? "")}[/]" : "[red]<unreadable>[/]",
                $"[yellow]{dataType}[/]"
            };

            if (isRefreshed)
            {
                var status = result.Value != null ? "[green]✓[/]" : "[red]✗[/]";
                row.Add(status);
            }

            table.AddRow(row.ToArray());
        }

        AnsiConsole.Write(table);
    }

    private void ShowHexDump(MemoryDump dump)
    {
        var table = new Table();
        table.AddColumn(new TableColumn("Address").Width(16));
        table.AddColumn(new TableColumn("Hex Data").Width(48));
        table.AddColumn(new TableColumn("ASCII").Width(16));

        for (int i = 0; i < dump.Data.Length; i += 16)
        {
            var address = dump.StartAddress + i;
            var hexPart = "";
            var asciiPart = "";

            // Build hex and ASCII parts
            for (int j = 0; j < 16; j++)
            {
                if (i + j < dump.Data.Length)
                {
                    var b = dump.Data[i + j];
                    hexPart += $"{b:X2} ";
                    asciiPart += (b >= 32 && b <= 126) ? (char)b : '.';
                }
                else
                {
                    hexPart += "   ";
                    asciiPart += " ";
                }

                // Add extra space after 8 bytes for readability
                if (j == 7)
                {
                    hexPart += " ";
                }
            }

            table.AddRow(
                $"[cyan]0x{address:X16}[/]",
                $"[white]{Markup.Escape(hexPart.TrimEnd())}[/]",
                $"[grey]{Markup.Escape(asciiPart)}[/]"
            );
        }

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[grey]Dumped {dump.Data.Length} bytes from 0x{dump.StartAddress:X}[/]");
    }

    private void ShowMemoryMaps(List<MemoryRegion> regions)
    {
        var table = new Table();
        table.AddColumn("Start Address");
        table.AddColumn("End Address");
        table.AddColumn("Size");
        table.AddColumn("Permissions");
        table.AddColumn("Path");

        foreach (var region in regions)
        {
            var sizeStr = region.Size < 1024 * 1024 
                ? $"{region.Size / 1024:N0} KB"
                : $"{region.Size / (1024 * 1024):N0} MB";

            table.AddRow(
                $"[cyan]0x{region.StartAddress:X}[/]",
                $"[cyan]0x{region.EndAddress:X}[/]",
                sizeStr,
                Markup.Escape(region.Permissions), // Escape permissions
                Markup.Escape(region.Path ?? "")   // Escape path
            );
        }

        AnsiConsole.Write(table);
    }
}
