using PZSE.CLI.Formatting;
using PZSE.Core.Save.Session;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellInfoCommand(ShellContext ctx) : Command<ShellPlayerArgSettings>
{
    public override int Execute(CommandContext context, ShellPlayerArgSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        SpectreRenderer.WritePlayerSummary(ctx.Console, ctx.State, session);
        return 0;
    }
}