using System.Text;
using PZSE.CLI.Commands;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var app = new CliApplication(AnsiConsole.Console);
return app.Run(args);
