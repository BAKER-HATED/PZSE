using PZSE.CLI.Formatting;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellListCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        SpectreRenderer.WritePlayersTable(ctx.Console, ctx.State);
        return 0;
    }
}