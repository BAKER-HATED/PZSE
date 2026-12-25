using System.Text;
using PZSE.CLI.Formatting;
using PZSE.CLI.Infrastructure;
using PZSE.CLI.Shell.Commands;
using RadLine;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell;

public sealed class InteractiveShell
{
    private readonly ShellContext _context;
    private readonly CommandApp _app;

    public InteractiveShell(IAnsiConsole console, TextReader? scriptedInput = null)
    {
        _context = new ShellContext(console, scriptedInput);
        _app = BuildShellApp(_context);
    }

    public int Run(string? initialDbPath = null)
    {
        try
        {
            _context.Console.MarkupLine("[bold orange1]Project Zomboid Save Editor[/] [grey](Spectre.Console.Cli + RadLine)[/]");
            _context.Console.MarkupLine("[grey]Type 'help' for commands, Tab to autocomplete, Up/Down for history, 'exit' to quit.[/]");

            if (!string.IsNullOrWhiteSpace(initialDbPath))
            {
                try
                {
                    _context.State.OpenFile(initialDbPath);
                    _context.Console.MarkupLine($"[green]Opened[/] {Markup.Escape(_context.State.FileName)} ({_context.State.Sessions.Count} player(s)).");
                    SpectreRenderer.WritePlayersTable(_context.Console, _context.State);
                }
                catch (Exception ex)
                {
                    _context.Console.MarkupLine($"[red]Error opening '{Markup.Escape(initialDbPath)}':[/] {Markup.Escape(ex.Message)}");
                }
            }

            if (_context.ScriptedInput is not null || System.Console.IsInputRedirected)
            {
                RunScripted(_context.ScriptedInput ?? System.Console.In);
            }
            else
            {
                RunRadLine();
            }

            return 0;
        }
        finally
        {
            _context.Dispose();
        }
    }

    private void RunScripted(TextReader reader)
    {
        while (!_context.ShouldExit)
        {
            string? line = reader.ReadLine();
            if (line is null) break;
            ProcessLine(line);
        }
    }

    private void RunRadLine()
    {
        var highlighter = new WordHighlighter(StringComparer.OrdinalIgnoreCase);
        foreach (string cmd in ShellCompletion.CommandNames)
        {
            highlighter.AddWord(cmd, new Style(Color.Orange1));
        }

        var editor = new LineEditor(_context.Console)
        {
            Prompt = new DynamicShellPrompt(_context),
            Completion = new ShellCompletion(_context),
            Highlighter = highlighter
        };

        // Bash / Emacs style bindings in addition to defaults (arrows, Home/End, Tab)
        editor.KeyBindings.Add<MoveHomeCommand>(ConsoleKey.A, ConsoleModifiers.Control);
        editor.KeyBindings.Add<MoveEndCommand>(ConsoleKey.E, ConsoleModifiers.Control);
        editor.KeyBindings.Add<PreviousHistoryCommand>(ConsoleKey.P, ConsoleModifiers.Control);
        editor.KeyBindings.Add<NextHistoryCommand>(ConsoleKey.N, ConsoleModifiers.Control);
        editor.KeyBindings.Add<MoveLeftCommand>(ConsoleKey.B, ConsoleModifiers.Control);
        editor.KeyBindings.Add<MoveRightCommand>(ConsoleKey.F, ConsoleModifiers.Control);
        editor.KeyBindings.Add<DeleteCommand>(ConsoleKey.D, ConsoleModifiers.Control);

        while (!_context.ShouldExit)
        {
            string? line = editor.ReadLine(CancellationToken.None).GetAwaiter().GetResult();
            if (line is null)
            {
                if (_context.State.ModifiedCount > 0 && !_context.ConfirmDiscard("There are unsaved changes. Exit anyway?"))
                {
                    continue;
                }
                break;
            }

            ProcessLine(line);
        }
    }

    private void ProcessLine(string line)
    {
        List<string> args = SplitCommandLine(line);
        if (args.Count == 0) return;

        if (args[0] is "?" or "help" && args.Count == 1)
        {
            _app.Run(["--help"]);
            return;
        }

        if (args[0] is "?" && args.Count > 1)
        {
            args[0] = "help";
        }

        if (args[0].Equals("help", StringComparison.OrdinalIgnoreCase) && args.Count > 1)
        {
            _app.Run([args[1], "--help"]);
            return;
        }

        _app.Run(args);
    }

    private static CommandApp BuildShellApp(ShellContext ctx)
    {
        var registrar = new SimpleTypeRegistrar();
        registrar.RegisterInstance(typeof(ShellContext), ctx);

        var app = new CommandApp(registrar);
        app.Configure(cfg =>
        {
            cfg.SetApplicationName("pzse");
            cfg.ConfigureConsole(ctx.Console);
            cfg.SetExceptionHandler((ex, _) =>
            {
                ctx.Console.MarkupLine($"[red]Error:[/] {Markup.Escape(ex.Message)}");
                return 1;
            });

            cfg.AddCommand<ShellOpenCommand>("open").WithDescription("Open a players.db file");
            cfg.AddCommand<ShellCloseCommand>("close").WithDescription("Close current database");
            cfg.AddCommand<ShellSavesCommand>("saves").WithDescription("Find players.db in default Zomboid/Saves");
            cfg.AddCommand<ShellListCommand>("list").WithAlias("ls").WithDescription("List players in database");
            cfg.AddCommand<ShellDbCommand>("db").WithDescription("Show database schema summary");
            cfg.AddCommand<ShellSelectCommand>("select").WithAlias("use").WithDescription("Select active player");
            cfg.AddCommand<ShellInfoCommand>("info").WithAlias("status").WithDescription("Show player summary");
            cfg.AddCommand<ShellHealthCommand>("health").WithAlias("parts").WithDescription("Show 17 body parts and injuries");
            cfg.AddCommand<ShellStatsCommand>("stats").WithDescription("Show all 24 CharacterStat values");
            cfg.AddCommand<ShellPerksCommand>("perks").WithAlias("traits").WithDescription("Show perks, XP, and traits");
            cfg.AddCommand<ShellInventoryCommand>("inventory").WithAlias("inv").WithDescription("Show inventory items");
            cfg.AddCommand<ShellReviveCommand>("revive").WithDescription("Revive player and clear SQL isDead");
            cfg.AddCommand<ShellHealCommand>("heal").WithDescription("Restore full health");
            cfg.AddCommand<ShellTpCommand>("tp").WithDescription("Teleport selected player");
            cfg.AddCommand<ShellSetCommand>("set").WithDescription("Edit a player field ('fields' for list)");
            cfg.AddCommand<ShellFieldsCommand>("fields").WithDescription("List editable fields for 'set'");
            cfg.AddCommand<ShellRmTraitCommand>("rm-trait").WithDescription("Remove a trait from selected player");
            cfg.AddCommand<ShellDiffCommand>("diff").WithAlias("changes").WithDescription("Show semantic and byte diffs");
            cfg.AddCommand<ShellTraceCommand>("trace").WithDescription("Show BLOB structure tree");
            cfg.AddCommand<ShellVerifyCommand>("verify").WithDescription("Verify parsing and byte-exact round-trip");
            cfg.AddCommand<ShellResetCommand>("reset").WithDescription("Reset selected player or all players");
            cfg.AddCommand<ShellSaveCommand>("save").WithAlias("export").WithDescription("Save/export database");
            cfg.AddCommand<ShellClearCommand>("clear").WithAlias("cls").WithDescription("Clear terminal screen");
            cfg.AddCommand<ShellExitCommand>("exit").WithAlias("quit").WithAlias("q").WithDescription("Exit shell");
        });

        return app;
    }

    public static List<string> SplitCommandLine(string input)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;
        char quoteChar = '\0';

        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (inQuotes)
            {
                if (c == quoteChar)
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c is '"' or '\'')
            {
                inQuotes = true;
                quoteChar = c;
            }
            else if (char.IsWhiteSpace(c))
            {
                if (current.Length > 0)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    private sealed class DynamicShellPrompt(ShellContext ctx) : ILineEditorPrompt
    {
        public (Markup Markup, int Margin) GetPrompt(ILineEditorState state, int line)
        {
            if (ctx.State.Database is null)
            {
                return (new Markup("[orange1]pzse[/][grey]>[/] "), 0);
            }

            string player = ctx.State.Selected is { } s
                ? $"{s.Record.Name ?? s.Record.Username ?? $"#{ctx.State.SelectedIndex + 1}"}{(ctx.State.IsModified(s) ? "*" : "")}"
                : "none";

            return (new Markup($"[orange1]pzse[/] [grey][[{Markup.Escape(ctx.State.FileName)} | {Markup.Escape(player)}]][/][orange1]>[/] "), 0);
        }
    }
}
