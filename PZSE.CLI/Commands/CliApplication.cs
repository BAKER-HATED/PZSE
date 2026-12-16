using System.ComponentModel;
using PZSE.CLI.Formatting;
using PZSE.CLI.Infrastructure;
using PZSE.CLI.Shell;
using PZSE.Core.Save;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using PZSE.Core.Trace;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Commands;

public sealed class CliOptions(IAnsiConsole console, TextReader? interactiveInput = null)
{
    public IAnsiConsole Console { get; } = console;
    public TextReader? InteractiveInput { get; } = interactiveInput;
}

public sealed class CliApplication(IAnsiConsole console)
{
    public CliApplication(TextWriter output, TextWriter error)
        : this(CreatePlainConsole(output))
    {
        _ = error;
    }

    private static IAnsiConsole CreatePlainConsole(TextWriter output)
    {
        IAnsiConsole c = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Out = new AnsiConsoleOutput(output),
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No
        });
        c.Profile.Width = 160;
        return c;
    }

    public int Run(string[] args, TextReader? interactiveInput = null)
    {
        if (args.Length == 1 && File.Exists(args[0]))
        {
            args = ["shell", args[0]];
        }

        var registrar = new SimpleTypeRegistrar();
        registrar.RegisterInstance(typeof(CliOptions), new CliOptions(console, interactiveInput));

        var app = new CommandApp(registrar);
        app.SetDefaultCommand<ShellCommand>();
        app.Configure(cfg =>
        {
            cfg.SetApplicationName("pzse");
            cfg.SetApplicationVersion("1.0.0");
            cfg.ConfigureConsole(console);
            cfg.SetExceptionHandler((ex, _) =>
            {
                console.MarkupLine($"[red]Error:[/] {Markup.Escape(ex.Message)}");
                return 1;
            });

            cfg.AddCommand<ShellCommand>("shell")
                .WithDescription("Start interactive bash-style REPL shell (RadLine)")
                .WithExample("shell")
                .WithExample("shell", "players.db");

            cfg.AddCommand<SavesCommand>("saves")
                .WithDescription("Find players.db files in default Zomboid/Saves directory");

            cfg.AddCommand<ListCommand>("list")
                .WithAlias("ls")
                .WithDescription("List all players in players.db")
                .WithExample("list", "players.db");

            cfg.AddCommand<InfoCommand>("info")
                .WithDescription("Show database or player details")
                .WithExample("info", "players.db")
                .WithExample("info", "players.db", "QuackyBoi");

            cfg.AddCommand<VerifyCommand>("verify")
                .WithDescription("Verify BLOB parsing and byte-for-byte round-trip")
                .WithExample("verify", "players.db");

            cfg.AddCommand<ReviveCommand>("revive")
                .WithDescription("Revive a character and clear SQL isDead")
                .WithExample("revive", "players.db", "QuackyBoi", "-o", "players.revived.db");

            cfg.AddCommand<HealCommand>("heal")
                .WithDescription("Restore full health without resetting hunger/thirst")
                .WithExample("heal", "players.db", "QuackyBoi", "--in-place");

            cfg.AddCommand<TpCommand>("tp")
                .WithDescription("Teleport a character to world coordinates")
                .WithExample("tp", "players.db", "QuackyBoi", "6500", "5500", "0", "--in-place");

            cfg.AddCommand<SetCommand>("set")
                .WithDescription("Set a character field, stat, body part health, or perk")
                .WithExample("set", "players.db", "QuackyBoi", "stat:Hunger", "0", "--in-place");

            cfg.AddCommand<FieldsCommand>("fields")
                .WithDescription("List all editable field names for 'set'");

            cfg.AddCommand<TraceCommand>("trace")
                .WithDescription("Dump parsed BLOB structure tree")
                .WithExample("trace", "players.db", "QuackyBoi", "--depth", "2");
        });

        return app.Run(args);
    }

    public static string GetDefaultSavesDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Zomboid", "Saves");

    public static void WriteSavedDatabases(IAnsiConsole console)
    {
        string savesRoot = GetDefaultSavesDirectory();
        console.MarkupLine($"[grey]Default Zomboid saves directory:[/] {Markup.Escape(savesRoot)}");
        if (!Directory.Exists(savesRoot))
        {
            console.MarkupLine("[yellow]Directory does not exist on this machine.[/]");
            return;
        }

        string[] files = Directory.GetFiles(savesRoot, "players.db", SearchOption.AllDirectories);
        if (files.Length == 0)
        {
            console.MarkupLine("[grey]No players.db files found.[/]");
            return;
        }

        foreach (string file in files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            var fi = new FileInfo(file);
            console.MarkupLine($"  [cyan]{Markup.Escape(file)}[/]  [grey]({fi.Length} bytes, {fi.LastWriteTime:yyyy-MM-dd HH:mm})[/]");
        }
    }
}

public sealed class ShellSettings : CommandSettings
{
    [CommandArgument(0, "[DB]")]
    [Description("Optional path to players.db to open immediately")]
    public string? DbPath { get; init; }
}

public sealed class ShellCommand(CliOptions opts) : Command<ShellSettings>
{
    public override int Execute(CommandContext context, ShellSettings settings, CancellationToken cancellationToken)
    {
        var shell = new InteractiveShell(opts.Console, opts.InteractiveInput);
        return shell.Run(settings.DbPath);
    }
}

public sealed class SavesCommand(CliOptions opts) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        CliApplication.WriteSavedDatabases(opts.Console);
        return 0;
    }
}

public sealed class DbSettings : CommandSettings
{
    [CommandArgument(0, "<DB>")]
    [Description("Path to players.db")]
    public string DbPath { get; init; } = string.Empty;
}

public sealed class ListCommand(CliOptions opts) : Command<DbSettings>
{
    public override int Execute(CommandContext context, DbSettings settings, CancellationToken cancellationToken)
    {
        using var state = new EditorState();
        state.OpenFile(settings.DbPath);
        SpectreRenderer.WriteDatabaseInfo(opts.Console, state);
        SpectreRenderer.WritePlayersTable(opts.Console, state);
        return 0;
    }
}

public sealed class InfoSettings : CommandSettings
{
    [CommandArgument(0, "<DB>")]
    [Description("Path to players.db")]
    public string DbPath { get; init; } = string.Empty;

    [CommandArgument(1, "[PLAYER]")]
    [Description("Optional player selector (#index, id, network:1, username, or name)")]
    public string? Player { get; init; }
}

public sealed class InfoCommand(CliOptions opts) : Command<InfoSettings>
{
    public override int Execute(CommandContext context, InfoSettings settings, CancellationToken cancellationToken)
    {
        using var state = new EditorState();
        state.OpenFile(settings.DbPath);
        if (string.IsNullOrWhiteSpace(settings.Player))
        {
            SpectreRenderer.WriteDatabaseInfo(opts.Console, state);
            SpectreRenderer.WritePlayersTable(opts.Console, state);
            return 0;
        }

        PlayerSession session = PlayerSelector.Resolve(state.Sessions, settings.Player);
        SpectreRenderer.WritePlayerSummary(opts.Console, state, session);
        return 0;
    }
}

public sealed class VerifyCommand(CliOptions opts) : Command<DbSettings>
{
    public override int Execute(CommandContext context, DbSettings settings, CancellationToken cancellationToken)
    {
        using var state = new EditorState();
        state.OpenFile(settings.DbPath);

        int failures = 0;
        foreach (PlayerSession session in state.Sessions)
        {
            string label = $"{session.Record.Table.ToSqlName()}#{session.Record.Id} ({session.Record.Name ?? session.Record.Username ?? "unnamed"})";
            if (session.ParseError is not null || session.Working is null)
            {
                opts.Console.MarkupLine($"[red][[FAIL]][/] {Markup.Escape(label)}: {Markup.Escape(session.ParseError?.Message ?? "unparsed")}");
                failures++;
                continue;
            }

            if (session.Working.TrailingBytes.Length > 0)
            {
                opts.Console.MarkupLine($"[red][[FAIL]][/] {Markup.Escape(label)}: {session.Working.TrailingBytes.Length} trailing bytes");
                failures++;
                continue;
            }

            byte[] reserialized = PlayerBlobCodec.Serialize(session.Working, session.Record.WorldVersion);
            ByteDiffResult diff = DiffOps.DiffBytes(session.OriginalBlob, reserialized);
            if (!diff.Identical)
            {
                opts.Console.MarkupLine($"[red][[FAIL]][/] {Markup.Escape(label)}: round-trip mismatch ({diff.ChangedBytes} B)");
                failures++;
                continue;
            }

            opts.Console.MarkupLine($"[green][[OK]][/]   {Markup.Escape(label)} · v{session.Record.WorldVersion} · {session.OriginalBlob.Length} B");
        }

        return failures == 0 ? 0 : 1;
    }
}

public abstract class OutputMutationSettings : CommandSettings
{
    [CommandArgument(0, "<DB>")]
    [Description("Path to players.db")]
    public string DbPath { get; init; } = string.Empty;

    [CommandArgument(1, "<PLAYER>")]
    [Description("Player selector (#index, id, network:1, username, or name)")]
    public string Player { get; init; } = string.Empty;

    [CommandOption("-o|--out <PATH>")]
    [Description("Write modified database to specified output path")]
    public string? OutPath { get; init; }

    [CommandOption("--in-place")]
    [Description("Overwrite source file (creates a .bak backup unless --no-backup is set)")]
    public bool InPlace { get; init; }

    [CommandOption("--no-backup")]
    [Description("Do not create a .bak backup file when using --in-place")]
    public bool NoBackup { get; init; }
}

public sealed class PlayerMutationSettings : OutputMutationSettings { }

public sealed class ReviveCommand(CliOptions opts) : Command<PlayerMutationSettings>
{
    public override int Execute(CommandContext context, PlayerMutationSettings settings, CancellationToken cancellationToken)
    {
        using var state = new EditorState();
        state.OpenFile(settings.DbPath);
        PlayerSession session = PlayerSelector.Resolve(state.Sessions, settings.Player);
        ShellContext.EnsureEditable(session);

        OperationResult res = HealthOps.RevivePlayer(session.Working!);
        session.IsDead = false;

        string saved = ShellContext.SaveDatabase(state, settings.DbPath, settings.OutPath, settings.InPlace, settings.NoBackup);
        opts.Console.MarkupLine($"[green]Revived[/] '{Markup.Escape(session.Record.Name ?? settings.Player)}': {res.Changes.Count} field(s) changed.");
        opts.Console.MarkupLine($"[grey]Saved to:[/] {Markup.Escape(saved)}");
        return 0;
    }
}

public sealed class HealCommand(CliOptions opts) : Command<PlayerMutationSettings>
{
    public override int Execute(CommandContext context, PlayerMutationSettings settings, CancellationToken cancellationToken)
    {
        using var state = new EditorState();
        state.OpenFile(settings.DbPath);
        PlayerSession session = PlayerSelector.Resolve(state.Sessions, settings.Player);
        ShellContext.EnsureEditable(session);

        OperationResult res = HealthOps.RestoreFullHealth(session.Working!);
        string saved = ShellContext.SaveDatabase(state, settings.DbPath, settings.OutPath, settings.InPlace, settings.NoBackup);
        opts.Console.MarkupLine($"[green]Healed[/] '{Markup.Escape(session.Record.Name ?? settings.Player)}': {res.Changes.Count} field(s) changed.");
        opts.Console.MarkupLine($"[grey]Saved to:[/] {Markup.Escape(saved)}");
        return 0;
    }
}

public sealed class TpSettings : OutputMutationSettings
{
    [CommandArgument(2, "<X>")]
    [Description("World X coordinate")]
    public float X { get; init; }

    [CommandArgument(3, "<Y>")]
    [Description("World Y coordinate")]
    public float Y { get; init; }

    [CommandArgument(4, "[Z]")]
    [Description("Optional floor Z level")]
    public float? Z { get; init; }
}

public sealed class TpCommand(CliOptions opts) : Command<TpSettings>
{
    public override int Execute(CommandContext context, TpSettings settings, CancellationToken cancellationToken)
    {
        using var state = new EditorState();
        state.OpenFile(settings.DbPath);
        PlayerSession session = PlayerSelector.Resolve(state.Sessions, settings.Player);
        ShellContext.EnsureEditable(session);

        session.Working!.MovingObject.X = settings.X;
        session.Working.MovingObject.Y = settings.Y;
        if (settings.Z.HasValue) session.Working.MovingObject.Z = settings.Z.Value;

        string saved = ShellContext.SaveDatabase(state, settings.DbPath, settings.OutPath, settings.InPlace, settings.NoBackup);
        opts.Console.MarkupLine(
            $"[green]Moved[/] '{Markup.Escape(session.Record.Name ?? settings.Player)}' to ({session.Working.MovingObject.X:0.##}, {session.Working.MovingObject.Y:0.##}, {session.Working.MovingObject.Z:0.##}).");
        opts.Console.MarkupLine($"[grey]Saved to:[/] {Markup.Escape(saved)}");
        return 0;
    }
}

public sealed class SetSettings : OutputMutationSettings
{
    [CommandArgument(2, "<FIELD>")]
    [Description("Field name (see 'fields' command)")]
    public string Field { get; init; } = string.Empty;

    [CommandArgument(3, "<VALUE>")]
    [Description("New value")]
    public string Value { get; init; } = string.Empty;
}

public sealed class SetCommand(CliOptions opts) : Command<SetSettings>
{
    public override int Execute(CommandContext context, SetSettings settings, CancellationToken cancellationToken)
    {
        using var state = new EditorState();
        state.OpenFile(settings.DbPath);
        PlayerSession session = PlayerSelector.Resolve(state.Sessions, settings.Player);
        string applied = FieldEditor.SetField(session, settings.Field, settings.Value);

        string saved = ShellContext.SaveDatabase(state, settings.DbPath, settings.OutPath, settings.InPlace, settings.NoBackup);
        opts.Console.MarkupLine($"[green]Updated[/] '{Markup.Escape(session.Record.Name ?? settings.Player)}': {Markup.Escape(applied)}");
        opts.Console.MarkupLine($"[grey]Saved to:[/] {Markup.Escape(saved)}");
        return 0;
    }
}

public sealed class FieldsCommand(CliOptions opts) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        SpectreRenderer.WriteSupportedFields(opts.Console);
        return 0;
    }
}

public sealed class TraceSettings : CommandSettings
{
    [CommandArgument(0, "<DB>")]
    [Description("Path to players.db")]
    public string DbPath { get; init; } = string.Empty;

    [CommandArgument(1, "<PLAYER>")]
    [Description("Player selector")]
    public string Player { get; init; } = string.Empty;

    [CommandOption("-d|--depth <DEPTH>")]
    [DefaultValue(3)]
    [Description("Maximum tree depth to print")]
    public int Depth { get; init; } = 3;

    [CommandOption("-o|--out <FILE>")]
    [Description("Write trace tree output to a text file")]
    public string? OutFile { get; init; }
}

public sealed class TraceCommand(CliOptions opts) : Command<TraceSettings>
{
    public override int Execute(CommandContext context, TraceSettings settings, CancellationToken cancellationToken)
    {
        using var state = new EditorState();
        state.OpenFile(settings.DbPath);
        PlayerSession session = PlayerSelector.Resolve(state.Sessions, settings.Player);
        ShellContext.EnsureParsed(session);

        TraceNode trace = PlayerBlobCodec.Trace(session.Working!, session.Record.WorldVersion);
        if (settings.OutFile is not null)
        {
            using var sw = new StreamWriter(settings.OutFile, false, System.Text.Encoding.UTF8);
            IAnsiConsole fileConsole = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Out = new AnsiConsoleOutput(sw),
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Interactive = InteractionSupport.No
            });
            SpectreRenderer.WriteTraceTree(fileConsole, trace, settings.Depth);
            opts.Console.MarkupLine($"[green]Trace written to[/] {Markup.Escape(settings.OutFile)}");
        }
        else
        {
            SpectreRenderer.WriteTraceTree(opts.Console, trace, settings.Depth);
        }

        return 0;
    }
}
