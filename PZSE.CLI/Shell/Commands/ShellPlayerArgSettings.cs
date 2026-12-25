using System.ComponentModel;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellPlayerArgSettings : CommandSettings
{
    [CommandArgument(0, "[PLAYER]")]
    [Description("Player selector (#index, id, network:1, username, or name)")]
    public string? Player { get; init; }
}
