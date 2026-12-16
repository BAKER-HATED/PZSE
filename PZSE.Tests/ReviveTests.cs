using PZSE.Core.Save;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Save.Ops;

namespace PZSE.Tests;

public class ReviveTests
{
    private const string DeadUsername = "QuackyBoi";

    private static (PlayerRecord Record, PlayerBlob Player) LoadPlayer(string username)
    {
        using PlayersDatabase db = TestHelpers.OpenSampleDatabase();
        PlayerRecord record = db.ListPlayers().Single(r => r.Username == username);
        PlayerBlob player = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);
        return (record, player);
    }

    [Fact]
    public void ReviveTurnsDeadCharacterIntoLivingOne()
    {
        (_, PlayerBlob player) = LoadPlayer(DeadUsername);

        Assert.True(HealthOps.IsDeadFromBlob(player));
        Assert.Equal(0.0, BodyDamageData.CalculateOverallHealth(player.BodyDamage.Parts));

        OperationResult result = HealthOps.RevivePlayer(player);

        Assert.False(HealthOps.IsDeadFromBlob(player));
        Assert.Equal(100.0, BodyDamageData.CalculateOverallHealth(player.BodyDamage.Parts));
        Assert.NotEmpty(result.Changes);
    }

    [Fact]
    public void ReviveClearsEveryPersistentDeathOrDamageState()
    {
        (_, PlayerBlob player) = LoadPlayer(DeadUsername);
        HealthOps.RevivePlayer(player);

        foreach (BodyPartData part in player.BodyDamage.Parts)
        {
            Assert.Equal(100f, part.Health);
            Assert.False(part.Bleeding);
            Assert.False(part.Bitten);
            Assert.False(part.Scratched);
            Assert.False(part.Cut);
            Assert.False(part.DeepWounded);
            Assert.False(part.Infected);
            Assert.False(part.FakeInfected);
            Assert.False(part.InfectedWound);
            Assert.Null(part.WoundInfectionLevel);
            Assert.Equal(0f, part.FractureTime);
            Assert.Equal(0f, part.BurnTime);
            Assert.False(part.HaveGlass);
            Assert.False(part.HaveBullet);
            Assert.Equal(0f, part.AdditionalPain);
            Assert.Equal(0f, part.BleedingTime);
        }

        Assert.Equal(-1f, player.BodyDamage.Main.InfectionTime);
        Assert.Equal(-1f, player.BodyDamage.Main.InfectionMortalityDuration);
        Assert.Equal(0f, player.BodyDamage.Main.ColdDamageStage);
        Assert.False(player.BodyDamage.Main.HasACold);

        Assert.Equal(0f, player.Stats["Pain"]);
        Assert.Equal(0f, player.Stats["ZombieInfection"]);
        Assert.Equal(0f, player.Stats["ZombieFever"]);
        Assert.Equal(0f, player.Stats["Poison"]);
        Assert.Equal(0f, player.Stats["FoodSickness"]);
        Assert.Equal(0f, player.Stats["Sickness"]);
        Assert.Equal(0f, player.Stats["Panic"]);

        Assert.Equal(0f, player.Stats["Hunger"]);
        Assert.Equal(0f, player.Stats["Thirst"]);
        Assert.Equal(0f, player.Stats["Fatigue"]);
        Assert.Equal(1f, player.Stats["Endurance"]);

        Assert.False(player.OnFire);
        Assert.False(player.Flags.DeathDragDown);
        Assert.True(player.Nutrition.Weight >= 35f);

        if (player.BodyDamage.Thermoregulator is { } thermo)
        {
            Assert.Equal(0f, thermo.ThermalDamage);
        }

        Assert.Equal(0, HealthOps.CountInjuries(player));
    }

    [Fact]
    public void RevivePreservesIdentityProgressionInventoryAndAppearance()
    {
        (PlayerRecord record, PlayerBlob player) = LoadPlayer(DeadUsername);
        PlayerBlob original = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);

        byte[][] beforeItemBodies = original.Inventory.Groups.Select(g => g.Item.Body.ToArray()).ToArray();

        HealthOps.RevivePlayer(player);

        Assert.Equal(original.Descriptor!.Forename, player.Descriptor!.Forename);
        Assert.Equal(original.Descriptor.Surname, player.Descriptor.Surname);
        Assert.Equal(original.Descriptor.Profession, player.Descriptor.Profession);
        Assert.Equal(original.Descriptor.Female, player.Descriptor.Female);
        Assert.Equal(original.DisplayName, player.DisplayName);

        Assert.Equal(original.HoursSurvived, player.HoursSurvived);
        Assert.Equal(original.ZombieKills, player.ZombieKills);
        Assert.Equal(original.SurvivorKills, player.SurvivorKills);

        Assert.Equal(original.Xp.TotalXp, player.Xp.TotalXp);
        Assert.Equal(original.Xp.Level, player.Xp.Level);
        Assert.Equal(original.Xp.XpMap.Select(e => (e.Perk, e.Xp)), player.Xp.XpMap.Select(e => (e.Perk, e.Xp)));
        Assert.Equal(original.Xp.PerkLevels.Select(e => (e.Perk, e.Level)), player.Xp.PerkLevels.Select(e => (e.Perk, e.Level)));
        Assert.Equal(original.Xp.Traits.Traits, player.Xp.Traits.Traits);

        Assert.Equal(original.MovingObject.X, player.MovingObject.X);
        Assert.Equal(original.MovingObject.Y, player.MovingObject.Y);
        Assert.Equal(original.MovingObject.Z, player.MovingObject.Z);

        Assert.True(original.Visual.ContentEquals(player.Visual));
        Assert.Equal(original.WornItems.Select(w => (w.Location, w.ItemIndex)), player.WornItems.Select(w => (w.Location, w.ItemIndex)));
        Assert.Equal(original.PrimaryHandIndex, player.PrimaryHandIndex);
        Assert.Equal(original.SecondaryHandIndex, player.SecondaryHandIndex);

        Assert.Equal(original.Inventory.CountItems(), player.Inventory.CountItems());
        Assert.Equal(beforeItemBodies.Length, player.Inventory.Groups.Count);
        for (int i = 0; i < beforeItemBodies.Length; i++)
        {
            Assert.Equal(beforeItemBodies[i], player.Inventory.Groups[i].Item.Body);
        }

        Assert.Equal(original.KnownRecipes, player.KnownRecipes);
        Assert.Equal(original.ReadBooks.Select(b => (b.FullType, b.AlreadyReadPages)), player.ReadBooks.Select(b => (b.FullType, b.AlreadyReadPages)));
        Assert.Equal(original.MovingObject.ModData is not null, player.MovingObject.ModData is not null);
        if (original.MovingObject.ModData is not null)
        {
            Assert.True(original.MovingObject.ModData.ContentEquals(player.MovingObject.ModData));
        }
    }

    [Fact]
    public void ReviveProducesBlobThatReparsesByteStably()
    {
        (PlayerRecord record, PlayerBlob player) = LoadPlayer(DeadUsername);
        HealthOps.RevivePlayer(player);

        byte[] blob = PlayerBlobCodec.Serialize(player);
        PlayerBlob reparsed = PlayerBlobCodec.Parse(blob, record.WorldVersion);

        Assert.False(HealthOps.IsDeadFromBlob(reparsed));
        Assert.Equal(100.0, BodyDamageData.CalculateOverallHealth(reparsed.BodyDamage.Parts));
        Assert.Empty(reparsed.TrailingBytes);

        Assert.Equal(-1, TestHelpers.FirstDifference(blob, PlayerBlobCodec.Serialize(reparsed)));
    }

    [Fact]
    public void ReviveChangesOnlyNeededBytes()
    {
        (PlayerRecord record, PlayerBlob player) = LoadPlayer(DeadUsername);
        HealthOps.RevivePlayer(player);
        byte[] blob = PlayerBlobCodec.Serialize(player);

        ByteDiffResult bytes = DiffOps.DiffBytes(record.Data, blob);
        Assert.False(bytes.Identical);
        Assert.Equal(bytes.BeforeLength, bytes.AfterLength);
        Assert.True(bytes.ChangedBytes > 0);
        Assert.True(bytes.ChangedBytes < record.Data.Length / 2);
    }

    [Fact]
    public void ReviveReportsSemanticChanges()
    {
        (PlayerRecord record, PlayerBlob player) = LoadPlayer(DeadUsername);
        PlayerBlob original = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);
        HealthOps.RevivePlayer(player);

        List<FieldChange> changes = DiffOps.DiffPlayers(original, player);
        Assert.Contains(changes, c => c.Path == "overallBodyHealth");
        Assert.Contains(changes, c => c.Path.EndsWith(".health", StringComparison.Ordinal));

        FieldChange overall = changes.Single(c => c.Path == "overallBodyHealth");
        Assert.Equal(0.0, overall.Before);
        Assert.Equal(100.0, overall.After);
    }

    [Fact]
    public void RestoreFullHealthHealsLivingCharacterAndLeavesSurvivalNeedsAlone()
    {
        (PlayerRecord record, PlayerBlob restored) = LoadPlayer("Gen. Waste");
        PlayerBlob original = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);

        Assert.True(HealthOps.CountInjuries(restored) > 0);
        HealthOps.RestoreFullHealth(restored);

        Assert.Equal(0, HealthOps.CountInjuries(restored));
        Assert.Equal(100.0, BodyDamageData.CalculateOverallHealth(restored.BodyDamage.Parts));
        Assert.Equal(original.Stats["Hunger"], restored.Stats["Hunger"]);
        Assert.Equal(original.Stats["Thirst"], restored.Stats["Thirst"]);
        Assert.Equal(original.Stats["Fatigue"], restored.Stats["Fatigue"]);

        PlayerBlob revived = PlayerBlobCodec.Parse(record.Data, record.WorldVersion);
        HealthOps.RevivePlayer(revived);
        Assert.Equal(0f, revived.Stats["Hunger"]);
        Assert.Equal(0f, revived.Stats["Thirst"]);
    }

    [Fact]
    public void RestoreFullHealthIsIdempotentAndStableAcrossSerialization()
    {
        (PlayerRecord record, PlayerBlob once) = LoadPlayer("盲獣mōjū");
        HealthOps.RestoreFullHealth(once);
        byte[] blobOnce = PlayerBlobCodec.Serialize(once);

        PlayerBlob twice = PlayerBlobCodec.Parse(blobOnce, record.WorldVersion);
        OperationResult secondResult = HealthOps.RestoreFullHealth(twice);
        Assert.Empty(secondResult.Changes);
        Assert.Equal(-1, TestHelpers.FirstDifference(blobOnce, PlayerBlobCodec.Serialize(twice)));
    }
}
