using PZSE.CLI.Formatting;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellFieldsCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        SpectreRenderer.WriteSupportedFields(ctx.Console);
        return 0;
    }
}
