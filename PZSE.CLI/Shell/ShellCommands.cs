using System.ComponentModel;
using System.Globalization;
using PZSE.CLI.Commands;
using PZSE.CLI.Formatting;
using PZSE.Core.Save;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell;

public sealed class ShellOpenSettings : CommandSettings
{
    [CommandArgument(0, "<PATH>")]
    [Description("Path to players.db")]
    public string Path { get; init; } = string.Empty;
}

public sealed class ShellOpenCommand(ShellContext ctx) : Command<ShellOpenSettings>
{
    public override int Execute(CommandContext context, ShellOpenSettings settings, CancellationToken cancellationToken)
    {
        if (ctx.State.ModifiedCount > 0 && !ctx.ConfirmDiscard("Discard unsaved changes and open another file?"))
        {
            return 0;
        }

        ctx.State.OpenFile(settings.Path);
        ctx.Console.MarkupLine($"[green]Opened[/] {Markup.Escape(ctx.State.FileName)} ({ctx.State.Sessions.Count} player(s)).");
        SpectreRenderer.WritePlayersTable(ctx.Console, ctx.State);
        return 0;
    }
}

public sealed class ShellCloseCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        if (ctx.State.ModifiedCount > 0 && !ctx.ConfirmDiscard("Discard unsaved changes and close database?"))
        {
            return 0;
        }

        ctx.State.Close();
        ctx.Console.MarkupLine("[grey]Database closed.[/]");
        return 0;
    }
}

public sealed class ShellSavesCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        CliApplication.WriteSavedDatabases(ctx.Console);
        return 0;
    }
}

public sealed class ShellListCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        SpectreRenderer.WritePlayersTable(ctx.Console, ctx.State);
        return 0;
    }
}

public sealed class ShellDbCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        SpectreRenderer.WriteDatabaseInfo(ctx.Console, ctx.State);
        return 0;
    }
}

public sealed class ShellPlayerArgSettings : CommandSettings
{
    [CommandArgument(0, "[PLAYER]")]
    [Description("Player selector (#index, id, network:1, username, or name)")]
    public string? Player { get; init; }
}

public sealed class ShellSelectSettings : CommandSettings
{
    [CommandArgument(0, "<PLAYER>")]
    [Description("Player selector (#index, id, network:1, username, or name)")]
    public string Player { get; init; } = string.Empty;
}

public sealed class ShellSelectCommand(ShellContext ctx) : Command<ShellSelectSettings>
{
    public override int Execute(CommandContext context, ShellSelectSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession chosen = ctx.ResolvePlayer(settings.Player);
        ctx.State.SelectedIndex = ctx.State.Sessions.IndexOf(chosen);
        ctx.Console.MarkupLine(
            $"[green]Selected #{ctx.State.SelectedIndex + 1}:[/] {Markup.Escape(chosen.Record.Name ?? "(unnamed)")} ({Markup.Escape(chosen.Record.Username ?? chosen.Record.Table.ToSqlName())})");
        return 0;
    }
}

public sealed class ShellInfoCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        SpectreRenderer.WritePlayerSummary(ctx.Console, ctx.State, session);
        return 0;
    }
}

public sealed class ShellHealthCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        ShellContext.EnsureParsed(session);
        SpectreRenderer.WriteBodyParts(ctx.Console, session.Working!);
        return 0;
    }
}

public sealed class ShellStatsCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        ShellContext.EnsureParsed(session);
        SpectreRenderer.WriteStats(ctx.Console, session.Working!);
        return 0;
    }
}

public sealed class ShellPerksCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        ShellContext.EnsureParsed(session);
        SpectreRenderer.WritePerksAndTraits(ctx.Console, session.Working!);
        return 0;
    }
}

public sealed class ShellInventoryCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        ShellContext.EnsureParsed(session);
        SpectreRenderer.WriteInventory(ctx.Console, session.Working!, session.Record.WorldVersion);
        return 0;
    }
}

public sealed class ShellReviveCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        ShellContext.EnsureEditable(session);
        OperationResult res = HealthOps.RevivePlayer(session.Working!);
        session.IsDead = false;
        ctx.Console.MarkupLine($"[green]Revived[/] '{Markup.Escape(session.Record.Name ?? "player")}': {res.Changes.Count} field(s) changed, isDead cleared.");
        return 0;
    }
}

public sealed class ShellHealCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        ShellContext.EnsureEditable(session);
        OperationResult res = HealthOps.RestoreFullHealth(session.Working!);
        ctx.Console.MarkupLine($"[green]Healed[/] '{Markup.Escape(session.Record.Name ?? "player")}': {res.Changes.Count} field(s) changed.");
        return 0;
    }
}

public sealed class ShellTpSettings : CommandSettings
{
    [CommandArgument(0, "<X>")]
    public float X { get; init; }

    [CommandArgument(1, "<Y>")]
    public float Y { get; init; }

    [CommandArgument(2, "[Z]")]
    public float? Z { get; init; }
}

public sealed class ShellTpCommand(ShellContext ctx) : Command<ShellTpSettings>
{
    public override int Execute(CommandContext context, ShellTpSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(null);
        ShellContext.EnsureEditable(session);
        session.Working!.MovingObject.X = settings.X;
        session.Working.MovingObject.Y = settings.Y;
        if (settings.Z.HasValue) session.Working.MovingObject.Z = settings.Z.Value;
        ctx.Console.MarkupLine($"[green]Position set[/] to ({session.Working.MovingObject.X:0.##}, {session.Working.MovingObject.Y:0.##}, {session.Working.MovingObject.Z:0.##}).");
        return 0;
    }
}

public sealed class ShellSetSettings : CommandSettings
{
    [CommandArgument(0, "<FIELD>")]
    public string Field { get; init; } = string.Empty;

    [CommandArgument(1, "<VALUE>")]
    public string Value { get; init; } = string.Empty;
}

public sealed class ShellSetCommand(ShellContext ctx) : Command<ShellSetSettings>
{
    public override int Execute(CommandContext context, ShellSetSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(null);
        string applied = FieldEditor.SetField(session, settings.Field, settings.Value);
        ctx.Console.MarkupLine($"[green]Updated:[/] {Markup.Escape(applied)}");
        return 0;
    }
}

public sealed class ShellFieldsCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        SpectreRenderer.WriteSupportedFields(ctx.Console);
        return 0;
    }
}

public sealed class ShellRmTraitSettings : CommandSettings
{
    [CommandArgument(0, "<TRAIT>")]
    public string Trait { get; init; } = string.Empty;
}

public sealed class ShellRmTraitCommand(ShellContext ctx) : Command<ShellRmTraitSettings>
{
    public override int Execute(CommandContext context, ShellRmTraitSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(null);
        ShellContext.EnsureEditable(session);
        if (!session.Working!.Xp.Traits.Traits.Remove(settings.Trait))
        {
            throw new InvalidOperationException($"Trait '{settings.Trait}' not found on player.");
        }
        ctx.Console.MarkupLine($"[green]Removed trait[/] '{Markup.Escape(settings.Trait)}'.");
        return 0;
    }
}

public sealed class ShellDiffCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        SpectreRenderer.WriteChanges(ctx.Console, ctx.State, session);
        return 0;
    }
}

public sealed class ShellTraceSettings : CommandSettings
{
    [CommandOption("-d|--depth <DEPTH>")]
    [DefaultValue(2)]
    public int Depth { get; init; } = 2;

    [CommandArgument(0, "[PLAYER]")]
    public string? Player { get; init; }
}

public sealed class ShellTraceCommand(ShellContext ctx) : Command<ShellTraceSettings>
{
    public override int Execute(CommandContext context, ShellTraceSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        ShellContext.EnsureParsed(session);
        SpectreRenderer.WriteTraceTree(
            ctx.Console,
            PlayerBlobCodec.Trace(session.Working!, session.Record.WorldVersion),
            settings.Depth);
        return 0;
    }
}

public sealed class ShellVerifyCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        int failures = 0;
        foreach (PlayerSession session in ctx.State.Sessions)
        {
            string label = $"{session.Record.Table.ToSqlName()}#{session.Record.Id} ({session.Record.Name ?? session.Record.Username ?? "unnamed"})";
            if (session.ParseError is not null || session.Working is null || session.Working.TrailingBytes.Length > 0)
            {
                ctx.Console.MarkupLine($"[red][[FAIL]][/] {Markup.Escape(label)}");
                failures++;
                continue;
            }

            byte[] reserialized = PlayerBlobCodec.Serialize(session.Working, session.Record.WorldVersion);
            ByteDiffResult diff = DiffOps.DiffBytes(session.OriginalBlob, reserialized);
            if (!diff.Identical)
            {
                ctx.Console.MarkupLine($"[red][[FAIL]][/] {Markup.Escape(label)}: round-trip mismatch ({diff.ChangedBytes} B)");
                failures++;
                continue;
            }

            ctx.Console.MarkupLine($"[green][[OK]][/]   {Markup.Escape(label)} · v{session.Record.WorldVersion} · {session.OriginalBlob.Length} B");
        }
        return failures == 0 ? 0 : 1;
    }
}

public sealed class ShellResetSettings : CommandSettings
{
    [CommandArgument(0, "[TARGET]")]
    [Description("Pass 'all' to reset all players, or omit to reset selected player")]
    public string? Target { get; init; }
}

public sealed class ShellResetCommand(ShellContext ctx) : Command<ShellResetSettings>
{
    public override int Execute(CommandContext context, ShellResetSettings settings, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        if (string.Equals(settings.Target, "all", StringComparison.OrdinalIgnoreCase))
        {
            ctx.State.ResetAll();
            ctx.Console.MarkupLine("[yellow]All player changes reset.[/]");
        }
        else
        {
            PlayerSession session = ctx.ResolvePlayer(settings.Target);
            ctx.State.ResetPlayer(session);
            ctx.Console.MarkupLine($"[yellow]Reset changes for[/] {Markup.Escape(session.Record.Name ?? "player")}.");
        }
        return 0;
    }
}

public sealed class ShellSaveSettings : CommandSettings
{
    [CommandArgument(0, "[PATH]")]
    public string? Path { get; init; }

    [CommandOption("--no-backup")]
    public bool NoBackup { get; init; }
}

public sealed class ShellSaveCommand(ShellContext ctx) : Command<ShellSaveSettings>
{
    public override int Execute(CommandContext context, ShellSaveSettings settings, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        string source = ctx.State.FilePath ?? ctx.State.FileName;
        string savedPath = settings.Path is not null
            ? ShellContext.SaveDatabase(ctx.State, source, outPath: settings.Path, inPlace: false, noBackup: settings.NoBackup)
            : ctx.State.FilePath is not null
                ? ShellContext.SaveDatabase(ctx.State, ctx.State.FilePath, outPath: null, inPlace: true, noBackup: settings.NoBackup)
                : throw new ArgumentException("Specify output path: save <path>");

        ctx.Console.MarkupLine($"[green]Exported database to:[/] {Markup.Escape(savedPath)}");
        return 0;
    }
}

public sealed class ShellClearCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        ctx.Console.Clear();
        return 0;
    }
}

public sealed class ShellExitCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        if (ctx.State.ModifiedCount > 0 && !ctx.ConfirmDiscard("There are unsaved changes. Exit anyway?"))
        {
            return 0;
        }

        ctx.ShouldExit = true;
        return 0;
    }
}
