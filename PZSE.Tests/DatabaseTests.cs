using PZSE.Core.Save;

namespace PZSE.Tests;

public class DatabaseTests
{
    [Fact]
    public void OpensSampleDatabase()
    {
        using PlayersDatabase db = TestHelpers.OpenSampleDatabase();
        Assert.Contains(PlayerTable.NetworkPlayers, db.Tables);
    }

    [Fact]
    public void RejectsFilesThatAreNotSqliteDatabases()
    {
        byte[] notADatabase = [1, 2, 3, 4, 5, 6, 7, 8];
        Assert.Throws<PlayersDatabaseException>(() => PlayersDatabase.Open(notADatabase));
    }

    [Fact]
    public void DescribesProjectZomboidSchema()
    {
        using PlayersDatabase db = TestHelpers.OpenSampleDatabase();
        DatabaseInfo info = db.Describe();
        string[] tableNames = info.Tables.Select(t => t.Name).ToArray();
        Assert.Contains("localPlayers", tableNames);
        Assert.Contains("networkPlayers", tableNames);

        TableInfo network = info.Tables.Single(t => t.Name == "networkPlayers");
        Assert.Equal(
            [
                "id", "world", "username", "playerIndex", "name", "steamid",
                "x", "y", "z", "worldversion", "data", "isDead"
            ],
            network.Columns.Select(c => c.Name).ToArray());

        Assert.Contains("inpusername", info.Indexes.Select(i => i.Name));
    }

    [Fact]
    public void EnumeratesPlayersAndExtractsBlobs()
    {
        using PlayersDatabase db = TestHelpers.OpenSampleDatabase();
        List<PlayerRecord> players = db.ListPlayers();
        Assert.Equal(3, players.Count);

        foreach (PlayerRecord player in players)
        {
            Assert.Equal(PlayerTable.NetworkPlayers, player.Table);
            Assert.True(player.Data.Length > 1000);
            Assert.Equal(249, player.WorldVersion);
            Assert.False(string.IsNullOrEmpty(player.Username));
        }

        PlayerRecord first = players[0];
        Assert.Equal("Alex Thomson", first.Name);
        Assert.Equal("QuackyBoi", first.Username);
        Assert.Equal("76561198102963660", first.SteamId);
        Assert.Equal(6138.2495f, first.X, 3);
    }

    [Fact]
    public void RoundTripsExportThroughReopen()
    {
        List<PlayerRecord> players;
        byte[] exported;
        using (PlayersDatabase db = TestHelpers.OpenSampleDatabase())
        {
            players = db.ListPlayers();
            exported = db.Export();
        }

        using PlayersDatabase reopened = PlayersDatabase.Open(exported);
        List<PlayerRecord> reloaded = reopened.ListPlayers();
        Assert.Equal(players.Count, reloaded.Count);
        Assert.Equal(players[0].Data, reloaded[0].Data);
    }

    [Fact]
    public void WritesModifiedBlobBackIntoRow()
    {
        List<PlayerRecord> players;
        PlayerRecord target;
        byte[] modified;
        byte[] exported;

        using (PlayersDatabase db = TestHelpers.OpenSampleDatabase())
        {
            players = db.ListPlayers();
            target = players[0];
            modified = target.Data.ToArray();
            modified[^1] ^= 0xff;
            db.UpdatePlayer(target with { Data = modified, IsDead = true });
            exported = db.Export();
        }

        using PlayersDatabase reopened = PlayersDatabase.Open(exported);
        List<PlayerRecord> after = reopened.ListPlayers();
        PlayerRecord updated = after.Single(p => p.Id == target.Id);
        Assert.Equal(modified, updated.Data);
        Assert.True(updated.IsDead);

        PlayerRecord other = after.First(p => p.Id != target.Id);
        Assert.Equal(players.Single(p => p.Id == other.Id).Data, other.Data);
    }
}
