using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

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
