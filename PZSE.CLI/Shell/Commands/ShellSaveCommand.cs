using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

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
