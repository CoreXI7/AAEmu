using System.Reflection;
using AAEmu.Game.Models.Game.Char;
using AAEmu.Game.Models.Game.NPChar;
using AAEmu.Game.Models.Game.Skills.Effects;
using AAEmu.Game.Models.Game.Units;

namespace AAEmu.UnitTests.Game.Models.Game.Skills.Effects;

public class KillNpcWithoutCorpseEffectTests
{
    private static Character CreateOnlineCharacter(uint id)
    {
        var character = new Character(new UnitCustomModelParams()) { Id = id, Name = $"Player{id}" };
        // The IsOnline setter notifies FriendMananger, which is not loaded in unit tests; set the backing field instead.
        var isOnlineField = typeof(Character).GetField("<IsOnline>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
        isOnlineField!.SetValue(character, true);
        return character;
    }

    /// <summary>
    /// Sets the damage dealers and the tagging player of an NPC, without TagTeam (no party involved)
    /// </summary>
    private static void SetTagging(Npc npc, Character tagger, params Character[] damageDealers)
    {
        var tagging = npc.CharacterTagging;
        var taggers = damageDealers.ToDictionary(c => c, _ => 100);
        typeof(Tagging).GetField("_taggers", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(tagging, taggers);
        typeof(Tagging).GetField("_tagger", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(tagging, tagger);
    }

    [Test]
    public async Task GetHuntCreditPlayers_TagShareDisabled_CreditsOnlyTagger()
    {
        // Arrange
        var npc = new Npc();
        var tagger = CreateOnlineCharacter(1);
        var otherDamageDealer = CreateOnlineCharacter(2);
        SetTagging(npc, tagger, tagger, otherDamageDealer);

        // Act
        var result = KillNpcWithoutCorpseEffect.GetHuntCreditPlayers(npc, false);

        // Assert
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Contains(tagger)).IsTrue();
        await Assert.That(result.Contains(otherDamageDealer)).IsFalse();
    }

    [Test]
    public async Task GetHuntCreditPlayers_TagShareEnabled_CreditsTaggerAndOtherContributors()
    {
        // Arrange
        var npc = new Npc();
        var tagger = CreateOnlineCharacter(1);
        var otherDamageDealer = CreateOnlineCharacter(2);
        SetTagging(npc, tagger, tagger, otherDamageDealer);

        // Act
        var result = KillNpcWithoutCorpseEffect.GetHuntCreditPlayers(npc, true);

        // Assert
        await Assert.That(result.Count).IsEqualTo(2);
        await Assert.That(result.Contains(tagger)).IsTrue();
        await Assert.That(result.Contains(otherDamageDealer)).IsTrue();
    }

    [Test]
    public async Task GetHuntCreditPlayers_TagShareEnabledTaggerAlsoContributor_CreditsTaggerOnce()
    {
        // Arrange
        var npc = new Npc();
        var tagger = CreateOnlineCharacter(1);
        SetTagging(npc, tagger, tagger);

        // Act
        var result = KillNpcWithoutCorpseEffect.GetHuntCreditPlayers(npc, true);

        // Assert
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Contains(tagger)).IsTrue();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GetHuntCreditPlayers_NobodyDamagedNpc_CreditsNobody(bool tagShareEnabled)
    {
        // Arrange
        var npc = new Npc();

        // Act
        var result = KillNpcWithoutCorpseEffect.GetHuntCreditPlayers(npc, tagShareEnabled);

        // Assert
        await Assert.That(result.Count).IsEqualTo(0);
    }

    [Test]
    public async Task GetEligibleTagPlayers_TaggerWithoutTeam_ReturnsTagger()
    {
        // Arrange
        var npc = new Npc();
        var tagger = CreateOnlineCharacter(1);
        var otherDamageDealer = CreateOnlineCharacter(2);
        SetTagging(npc, tagger, tagger, otherDamageDealer);

        // Act
        var result = npc.GetEligibleTagPlayers();

        // Assert
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Contains(tagger)).IsTrue();
    }
}
