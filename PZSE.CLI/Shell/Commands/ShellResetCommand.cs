using System.ComponentModel;
using PZSE.CLI.Formatting;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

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
            foreach (PlayerSession session in ctx.State.Sessions)
            {
                List<FieldChange> reverted = GetRevertedChanges(ctx.State, session);
                if (reverted.Count == 0) continue;
                ctx.Console.MarkupLine($"[yellow]Reset[/] {Markup.Escape(session.Record.Name ?? "player")}: {reverted.Count} field(s) reverted.");
                SpectreRenderer.WriteFieldChanges(ctx.Console, reverted);
            }
            ctx.State.ResetAll();
            ctx.Console.MarkupLine("[yellow]All player changes reset.[/]");
        }
        else
        {
            PlayerSession session = ctx.ResolvePlayer(settings.Target);
            List<FieldChange> reverted = GetRevertedChanges(ctx.State, session);
            ctx.State.ResetPlayer(session);
            ctx.Console.MarkupLine($"[yellow]Reset changes for[/] {Markup.Escape(session.Record.Name ?? "player")}: {reverted.Count} field(s) reverted.");
            SpectreRenderer.WriteFieldChanges(ctx.Console, reverted);
        }
        return 0;
    }

    private static List<FieldChange> GetRevertedChanges(EditorState state, PlayerSession session) =>
        state.GetChanges(session)
            .Select(c => new FieldChange(c.Path, c.Label, c.After, c.Before))
            .ToList();
}
