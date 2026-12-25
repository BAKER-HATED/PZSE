using PZSE.CLI.Commands;
using PZSE.CLI.Shell;
using PZSE.Core.Save;
using PZSE.Core.Save.Ops;
using Spectre.Console;

namespace PZSE.Tests;

public class CliTests
{
    [Fact]
    public void VerifyAndListSampleDatabase()
    {
        var outWriter = new StringWriter();
        var errWriter = new StringWriter();
        var app = new CliApplication(outWriter, errWriter);

        int verifyCode = app.Run(["verify", TestHelpers.SampleDbPath]);
        Assert.Equal(0, verifyCode);
        Assert.Contains("[OK]", outWriter.ToString());
        Assert.Equal(string.Empty, errWriter.ToString());

        outWriter.GetStringBuilder().Clear();
        int listCode = app.Run(["list", TestHelpers.SampleDbPath]);
        Assert.Equal(0, listCode);
        string listOut = outWriter.ToString();
        Assert.Contains("QuackyBoi", listOut);
        Assert.Contains("DEAD", listOut);

        outWriter.GetStringBuilder().Clear();
        int infoCode = app.Run(["info", TestHelpers.SampleDbPath, "QuackyBoi"]);
        Assert.Equal(0, infoCode);
        Assert.Equal(string.Empty, errWriter.ToString());
        string infoOut = outWriter.ToString();
        Assert.Contains("QuackyBoi", infoOut);
        Assert.Contains("Overall HP", infoOut);
        Assert.DoesNotContain("Error:", infoOut);
    }

    [Fact]
    public void ReviveCommandExportsWorkingSave()
    {
        string tempOut = Path.Combine(Path.GetTempPath(), $"pzse_cli_revive_{Guid.NewGuid():N}.db");
        try
        {
            var outWriter = new StringWriter();
            var errWriter = new StringWriter();
            var app = new CliApplication(outWriter, errWriter);

            int code = app.Run(["revive", TestHelpers.SampleDbPath, "QuackyBoi", "-o", tempOut]);
            Assert.Equal(0, code);
            Assert.True(File.Exists(tempOut));
            string reviveOut = outWriter.ToString();
            Assert.Contains("bodyDamage.parts.", reviveOut);
            Assert.Contains(" -> 100", reviveOut);

            using PlayersDatabase db = PlayersDatabase.OpenFile(tempOut);
            PlayerRecord quacky = db.ListPlayers().Single(r => r.Username == "QuackyBoi");
            Assert.False(quacky.IsDead);
            PlayerBlob blob = PlayerBlobCodec.Parse(quacky.Data, quacky.WorldVersion);
            Assert.False(HealthOps.IsDeadFromBlob(blob));
        }
        finally
        {
            if (File.Exists(tempOut)) File.Delete(tempOut);
        }
    }

    [Fact]
    public void SetAndTeleportCommandsUpdateFields()
    {
        string tempOut = Path.Combine(Path.GetTempPath(), $"pzse_cli_tp_{Guid.NewGuid():N}.db");
        try
        {
            var outWriter = new StringWriter();
            var errWriter = new StringWriter();
            var app = new CliApplication(outWriter, errWriter);

            Assert.Equal(0, app.Run(["tp", TestHelpers.SampleDbPath, "QuackyBoi", "5000.5", "6000.25", "1", "-o", tempOut]));
            Assert.Equal(0, app.Run(["set", tempOut, "QuackyBoi", "forename", "Testy", "--in-place", "--no-backup"]));
            Assert.Equal(0, app.Run(["set", tempOut, "QuackyBoi", "stat:Hunger", "0.25", "--in-place", "--no-backup"]));
            string cmdOut = outWriter.ToString();
            Assert.Contains("x:", cmdOut);
            Assert.Contains(" -> 5000.5", cmdOut);
            Assert.Contains("descriptor.forename:", cmdOut);
            Assert.Contains(" -> Testy", cmdOut);
            Assert.Contains("stats.Hunger:", cmdOut);
            Assert.Contains(" -> 0.25", cmdOut);

            using PlayersDatabase db = PlayersDatabase.OpenFile(tempOut);
            PlayerRecord quacky = db.ListPlayers().Single(r => r.Username == "QuackyBoi");
            PlayerBlob blob = PlayerBlobCodec.Parse(quacky.Data, quacky.WorldVersion);

            Assert.Equal(5000.5f, blob.MovingObject.X, 2);
            Assert.Equal(6000.25f, blob.MovingObject.Y, 2);
            Assert.Equal(1f, blob.MovingObject.Z, 2);
            Assert.Equal("Testy", blob.Descriptor!.Forename);
            Assert.Equal(0.25f, blob.Stats["Hunger"], 3);
        }
        finally
        {
            if (File.Exists(tempOut)) File.Delete(tempOut);
        }
    }

    [Fact]
    public void InteractiveShellHandlesSessionWorkflow()
    {
        string tempOut = Path.Combine(Path.GetTempPath(), $"pzse_cli_shell_{Guid.NewGuid():N}.db");
        try
        {
            string script = string.Join('\n',
                $"open \"{TestHelpers.SampleDbPath}\"",
                "select QuackyBoi",
                "info",
                "health",
                "revive",
                "set zombieKills 77",
                "diff",
                $"save \"{tempOut}\"",
                "close",
                "exit");

            var outWriter = new StringWriter();
            var errWriter = new StringWriter();
            var app = new CliApplication(outWriter, errWriter);

            int code = app.Run(["shell"], new StringReader(script));
            Assert.Equal(0, code);
            Assert.Equal(string.Empty, errWriter.ToString());

            string output = outWriter.ToString();
            Assert.DoesNotContain("Error:", output);
            Assert.DoesNotContain("Discard unsaved changes", output);
            Assert.Contains("Database closed.", output);
            Assert.Contains("Overall HP", output);
            Assert.Contains("Revived", output);
            Assert.Contains("bodyDamage.parts.", output);
            Assert.Contains(" -> 100", output);
            Assert.Contains("zombieKills:", output);
            Assert.Contains(" -> 77", output);

            using PlayersDatabase db = PlayersDatabase.OpenFile(tempOut);
            PlayerRecord quacky = db.ListPlayers().Single(r => r.Username == "QuackyBoi");
            PlayerBlob blob = PlayerBlobCodec.Parse(quacky.Data, quacky.WorldVersion);
            Assert.Equal(77, blob.ZombieKills);
            Assert.False(HealthOps.IsDeadFromBlob(blob));
        }
        finally
        {
            if (File.Exists(tempOut)) File.Delete(tempOut);
        }
    }

    [Fact]
    public void HelpFieldsAndTabCompletionWork()
    {
        var outWriter = new StringWriter();
        var errWriter = new StringWriter();
        var app = new CliApplication(outWriter, errWriter);

        Assert.Equal(0, app.Run(["--help"]));
        string help = outWriter.ToString();
        Assert.Contains("revive", help);
        Assert.Contains("shell", help);

        outWriter.GetStringBuilder().Clear();
        Assert.Equal(0, app.Run(["fields"]));
        Assert.Contains("stat:<StatId>", outWriter.ToString());

        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Out = new AnsiConsoleOutput(new StringWriter()),
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors
        });
        using var ctx = new ShellContext(console);
        ctx.State.OpenFile(TestHelpers.SampleDbPath);
        ctx.State.SelectedIndex = 0;

        var completion = new ShellCompletion(ctx);
        Assert.Contains("revive", completion.GetCompletions("", "rev", ""));
        Assert.Contains("QuackyBoi", completion.GetCompletions("select ", "Qua", ""));
        Assert.Contains("stat:Hunger", completion.GetCompletions("set ", "stat:Hun", ""));
    }

    [Fact]
    public void SaveInPlaceClearsModifiedFlagBeforeClose()
    {
        string tempDb = Path.Combine(Path.GetTempPath(), $"pzse_cli_inplace_{Guid.NewGuid():N}.db");
        File.Copy(TestHelpers.SampleDbPath, tempDb);
        try
        {
            string script = string.Join('\n',
                $"open \"{tempDb}\"",
                "select QuackyBoi",
                "set zombieKills 88",
                "save --no-backup",
                "diff",
                "close",
                "exit");

            var outWriter = new StringWriter();
            var errWriter = new StringWriter();
            var app = new CliApplication(outWriter, errWriter);

            int code = app.Run(["shell"], new StringReader(script));
            Assert.Equal(0, code);
            Assert.Equal(string.Empty, errWriter.ToString());

            string output = outWriter.ToString();
            Assert.DoesNotContain("Discard unsaved changes", output);
            Assert.Contains("No semantic changes.", output);
            Assert.Contains("Database closed.", output);
        }
        finally
        {
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }
}
