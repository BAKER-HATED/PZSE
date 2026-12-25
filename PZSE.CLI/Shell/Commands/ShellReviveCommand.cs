using PZSE.CLI.Commands;
using PZSE.CLI.Formatting;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellReviveCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        IReadOnlyList<FieldChange> changes = FieldEditor.Revive(session);
        ctx.Console.MarkupLine($"[green]Revived[/] '{Markup.Escape(session.Record.Name ?? "player")}': {changes.Count} field(s) changed.");
        SpectreRenderer.WriteFieldChanges(ctx.Console, changes);
        return 0;
    }
}
