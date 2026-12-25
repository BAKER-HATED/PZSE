using PZSE.CLI.Formatting;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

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
        ctx.Console.MarkupLine($"[green]Removed trait[/] '{Markup.Escape(settings.Trait)}':");
        SpectreRenderer.WriteFieldChanges(ctx.Console, [new FieldChange($"traits.{settings.Trait}", $"Trait {settings.Trait}", true, false)]);
        return 0;
    }
}
