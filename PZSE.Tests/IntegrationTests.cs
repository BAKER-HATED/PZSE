using PZSE.Core.Save;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;

namespace PZSE.Tests;

public class IntegrationTests
{
    private const string DeadUsername = "QuackyBoi";

    [Fact]
    public void EndToEndRevivesExportsAndReopensCleanly()
    {
        List<PlayerRecord> records;
        PlayerRecord target;
        PlayerBlob before;
        byte[] exported;

        using (PlayersDatabase db = TestHelpers.OpenSampleDatabase())
        {
            records = db.ListPlayers();
            target = records.Single(r => r.Username == DeadUsername);
            before = PlayerBlobCodec.Parse(target.Data, target.WorldVersion);
            Assert.True(HealthOps.IsDeadFromBlob(before));

            PlayerBlob working = PlayerBlobCodec.Parse(target.Data, target.WorldVersion);
            HealthOps.RevivePlayer(working);
            byte[] newBlob = PlayerBlobCodec.Serialize(working, target.WorldVersion);

            db.UpdatePlayer(target with { Data = newBlob, IsDead = false });
            exported = db.Export();
        }

        using PlayersDatabase reopened = PlayersDatabase.Open(exported);
        List<PlayerRecord> after = reopened.ListPlayers();
        Assert.Equal(records.Count, after.Count);

        PlayerRecord revived = after.Single(r => r.Username == DeadUsername);
        Assert.False(revived.IsDead);

        PlayerBlob player = PlayerBlobCodec.Parse(revived.Data, revived.WorldVersion);
        Assert.False(HealthOps.IsDeadFromBlob(player));
        Assert.Equal(100.0, BodyDamageData.CalculateOverallHealth(player.BodyDamage.Parts));
        Assert.Equal(0, HealthOps.CountInjuries(player));
        Assert.Empty(player.TrailingBytes);

        Assert.Equal(before.Descriptor!.Forename, player.Descriptor!.Forename);
        Assert.Equal(before.Descriptor.Surname, player.Descriptor.Surname);
        Assert.Equal(before.Descriptor.Profession, player.Descriptor.Profession);
        Assert.Equal(before.Xp.Traits.Traits, player.Xp.Traits.Traits);
        Assert.True(before.Visual.ContentEquals(player.Visual));
        Assert.Equal(before.ZombieKills, player.ZombieKills);
        Assert.Equal(before.HoursSurvived, player.HoursSurvived);
        Assert.Equal(before.Inventory.CountItems(), player.Inventory.CountItems());
        Assert.Equal(before.MovingObject.X, player.MovingObject.X);
        Assert.Equal(target.SteamId, revived.SteamId);

        foreach (PlayerRecord original in records)
        {
            if (original.Username == DeadUsername) continue;
            PlayerRecord same = after.Single(r => r.Id == original.Id);
            Assert.Equal(-1, TestHelpers.FirstDifference(original.Data, same.Data));
            Assert.Equal(original.IsDead, same.IsDead);
        }
    }

    [Fact]
    public void KeepsConditionalPayloadsConsistentWhenFlagsToggled()
    {
        PlayerRecord record;
        using (PlayersDatabase db = TestHelpers.OpenSampleDatabase())
        {
            record = db.ListPlayers()[0];
        }

        PlayerBlob player = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);
        BodyPartData part = player.BodyDamage.Parts[0];

        Assert.False(part.Bandaged);
        Assert.Null(part.BandageLife);

        part.Bandaged = true;
        part.BandageLife = 100f;
        part.InfectedWound = true;
        part.WoundInfectionLevel = 5f;
        part.Splint = true;
        part.SplintFactor = 1f;

        byte[] grown = PlayerBlobCodec.Serialize(player, record.WorldVersion);
        Assert.Equal(record.Data.Length + 12, grown.Length);

        PlayerBlob reparsed = PlayerBlobCodec.Parse(grown, record.WorldVersion);
        Assert.Equal(100f, reparsed.BodyDamage.Parts[0].BandageLife);
        Assert.Equal(5f, reparsed.BodyDamage.Parts[0].WoundInfectionLevel);
        Assert.Equal(1f, reparsed.BodyDamage.Parts[0].SplintFactor);
        Assert.Empty(reparsed.TrailingBytes);
        Assert.Equal(-1, TestHelpers.FirstDifference(grown, PlayerBlobCodec.Serialize(reparsed)));

        reparsed.BodyDamage.Parts[0].Bandaged = false;
        reparsed.BodyDamage.Parts[0].BandageLife = null;
        reparsed.BodyDamage.Parts[0].InfectedWound = false;
        reparsed.BodyDamage.Parts[0].WoundInfectionLevel = null;
        reparsed.BodyDamage.Parts[0].Splint = false;
        reparsed.BodyDamage.Parts[0].SplintFactor = null;
        Assert.Equal(-1, TestHelpers.FirstDifference(PlayerBlobCodec.Serialize(reparsed), record.Data));
    }

    [Fact]
    public void RejectsBlobThatDoesNotMatchDeclaredWorldVersion()
    {
        PlayerRecord record;
        using (PlayersDatabase db = TestHelpers.OpenSampleDatabase())
        {
            record = db.ListPlayers()[0];
        }

        ParseResult result = PlayerBlobCodec.TryParse(record.Data, 201);
        bool misparsed = result.Error is not null || (result.Player?.TrailingBytes.Length ?? 0) > 0;
        Assert.True(misparsed);
    }

    [Fact]
    public void EditorStateTracksModificationsResetsAndExports()
    {
        using var state = new EditorState();
        state.OpenFile(TestHelpers.SampleDbPath);

        Assert.Equal(3, state.Sessions.Count);
        Assert.Equal(0, state.ModifiedCount);

        PlayerSession quacky = state.Sessions.Single(s => s.Record.Username == DeadUsername);
        Assert.True(quacky.IsDeadEffective);
        Assert.False(state.IsModified(quacky));

        HealthOps.RevivePlayer(quacky.Working!);
        quacky.IsDead = false;
        quacky.Working!.MovingObject.X = 1234.5f;
        Assert.True(state.IsModified(quacky));
        Assert.Equal(1, state.ModifiedCount);
        Assert.NotEmpty(state.GetChanges(quacky));

        byte[] exported = state.Export();
        using PlayersDatabase reopened = PlayersDatabase.Open(exported);
        PlayerRecord updated = reopened.ListPlayers().Single(r => r.Username == DeadUsername);
        Assert.Equal(1234.5f, updated.X, 3);
        Assert.False(updated.IsDead);

        state.ResetPlayer(quacky);
        Assert.False(state.IsModified(quacky));
        Assert.Equal(0, state.ModifiedCount);
    }
}
