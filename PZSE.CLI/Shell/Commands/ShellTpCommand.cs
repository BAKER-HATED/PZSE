using PZSE.CLI.Commands;
using PZSE.CLI.Formatting;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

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
        IReadOnlyList<FieldChange> changes = FieldEditor.Teleport(session, settings.X, settings.Y, settings.Z);
        ctx.Console.MarkupLine($"[green]Moved[/] '{Markup.Escape(session.Record.Name ?? "player")}':");
        SpectreRenderer.WriteFieldChanges(ctx.Console, changes);
        return 0;
    }
}
