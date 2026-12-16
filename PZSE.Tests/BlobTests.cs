using PZSE.Core.Save;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Trace;

namespace PZSE.Tests;

public class BlobTests
{
    [Fact]
    public void ParsesEveryPlayerInSampleDatabase()
    {
        using PlayersDatabase db = TestHelpers.OpenSampleDatabase();
        List<PlayerRecord> players = db.ListPlayers();
        Assert.NotEmpty(players);

        foreach (PlayerRecord record in players)
        {
            ParseResult result = PlayerBlobCodec.TryParse(record.Data, record.WorldVersion);
            Assert.Null(result.Error);
            Assert.NotNull(result.Player);
        }
    }

    [Fact]
    public void ConsumesBlobExactlyLeavingNoTrailingBytes()
    {
        using PlayersDatabase db = TestHelpers.OpenSampleDatabase();
        foreach (PlayerRecord record in db.ListPlayers())
        {
            PlayerBlob player = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);
            Assert.Empty(player.TrailingBytes);
        }
    }

    [Fact]
    public void RoundTripsEveryPlayerBlobByteForByte()
    {
        using PlayersDatabase db = TestHelpers.OpenSampleDatabase();
        foreach (PlayerRecord record in db.ListPlayers())
        {
            PlayerBlob player = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);
            byte[] reserialized = PlayerBlobCodec.Serialize(player);

            int diff = TestHelpers.FirstDifference(record.Data, reserialized);
            Assert.True(
                diff == -1,
                $"Player \"{record.Username}\" differs at offset {diff} (0x{diff:x}). Lengths: {record.Data.Length} vs {reserialized.Length}");
            Assert.Equal(record.Data.Length, reserialized.Length);
        }
    }

    [Fact]
    public void DecodesRecognisableCharacterData()
    {
        using PlayersDatabase db = TestHelpers.OpenSampleDatabase();
        List<PlayerRecord> records = db.ListPlayers();

        foreach (PlayerRecord record in records)
        {
            PlayerBlob player = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);
            Assert.NotNull(player.Descriptor);
            string fullName = $"{player.Descriptor!.Forename} {player.Descriptor.Surname}".Trim();
            Assert.Equal(record.Name, fullName);

            Assert.Equal(record.X, player.MovingObject.X, 3);
            Assert.Equal(record.Y, player.MovingObject.Y, 3);
            Assert.Equal(record.Z, player.MovingObject.Z, 3);

            Assert.Equal(17, player.BodyDamage.Parts.Count);
            Assert.True(player.Inventory.CountItems() >= 0);

            double overall = BodyDamageData.CalculateOverallHealth(player.BodyDamage.Parts);
            Assert.InRange(overall, 0.0, 100.0);
        }

        PlayerRecord quacky = records.Single(r => r.Username == "QuackyBoi");
        PlayerBlob deadPlayer = PlayerBlobCodec.Parse(quacky.Data, quacky.WorldVersion);
        Assert.Equal(0.0, BodyDamageData.CalculateOverallHealth(deadPlayer.BodyDamage.Parts));
    }

    [Fact]
    public void ProducesNestedTraceCoveringWholeBlob()
    {
        using PlayersDatabase db = TestHelpers.OpenSampleDatabase();
        PlayerRecord record = db.ListPlayers()[0];
        PlayerBlob player = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);
        TraceNode trace = PlayerBlobCodec.Trace(player);

        Assert.Equal(record.Data.Length, trace.Size);
        Assert.NotEmpty(trace.Children);

        string[] names = trace.Children.Select(c => c.Name).ToArray();
        Assert.Contains("IsoMovingObject", names);
        Assert.Contains("IsoGameCharacter", names);
        Assert.Contains("IsoPlayer", names);

        int expected = 0;
        void Walk(TraceNode node)
        {
            Assert.Equal(expected, node.Offset);
            if (node.Children.Count == 0)
            {
                expected += node.Size;
                return;
            }
            foreach (TraceNode child in node.Children)
            {
                Walk(child);
            }
            Assert.Equal(node.Offset + node.Size, expected);
        }

        foreach (TraceNode child in trace.Children)
        {
            Walk(child);
        }
        Assert.Equal(record.Data.Length, expected);

        TraceNode iso = trace.Children.Single(c => c.Name == "IsoMovingObject");
        TraceNode xField = iso.Children.Single(c => c.Name == "x");
        Assert.Equal("float32", xField.Type);
        Assert.Contains("IsoMovingObject", xField.Source);
        Assert.Equal(record.X, Convert.ToSingle(xField.Value), 3);
    }
}
