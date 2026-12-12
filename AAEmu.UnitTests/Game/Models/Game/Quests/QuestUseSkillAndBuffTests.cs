using System.Reflection;

using AAEmu.Commons.Utils;
using AAEmu.Game.Core.Managers;
using AAEmu.Game.Core.Managers.World;
using AAEmu.Game.Core.Network.Game;
using AAEmu.Game.Models.Game.Char;
using AAEmu.Game.Models.Game.Quests;
using AAEmu.Game.Models.Game.Quests.Templates;
using AAEmu.Game.Models.Game.Skills;
using AAEmu.Game.Models.Game.Skills.Static;
using AAEmu.Game.Models.Game.Skills.Templates;
using AAEmu.Game.Models.Game.Units;

namespace AAEmu.UnitTests.Game.Models.Game.Quests;

/// <summary>
/// Some quest_components reference a skill that is not in the skills table (quest 2474 uses skill 20315).
/// Casting it threw inside the quest evaluation; the quest must skip that skill and still apply the
/// component's buff, while existing skills are still cast.
/// </summary>
[NotInParallel]
public class QuestUseSkillAndBuffTests
{
    private const uint MissingSkillId = 20315;
    private const uint ExistingSkillId = 100;
    private const uint BuffId = 200;

    private FieldInfo _skillInstanceField;
    private object _previousSkillManager;
    private Mock<ISkillManager> _skillManager;
    private Mock<IBuffs> _buffs;

    [Before(Test)]
    public void Setup()
    {
        _skillManager = Mock.Of<ISkillManager>();
        _skillManager.GetSkillTemplate(ExistingSkillId).Returns(new SkillTemplate { Id = ExistingSkillId });
        _skillManager.GetBuffTemplate(BuffId).Returns(new BuffTemplate { Id = BuffId });
        _buffs = Mock.Of<IBuffs>();

        // Unit.UseSkill resolves the skill through the SkillManager singleton, which knows no skills here either.
        var globalSkillManager = new SkillManager(Mock.Of<IAnimationManager>().Object, Mock.Of<IPlotManager>().Object);
        typeof(SkillManager).GetField("_skills", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(globalSkillManager, new Dictionary<uint, SkillTemplate>());
        _skillInstanceField = typeof(Singleton<SkillManager>).GetField("s_instance", BindingFlags.Static | BindingFlags.NonPublic)!;
        _previousSkillManager = _skillInstanceField.GetValue(null);
        _skillInstanceField.SetValue(null, globalSkillManager);
    }

    [After(Test)]
    public void Teardown()
    {
        _skillInstanceField.SetValue(null, _previousSkillManager);
    }

    [Test]
    public async Task UseSkillAndBuff_MissingSkill_DoesNotThrowAndStillAddsBuff()
    {
        // A plain character: casting the missing skill would run the real Unit.UseSkill
        var owner = new QuestOwner { Buffs = _buffs.Object };
        var quest = CreateQuest(owner);
        var component = new QuestComponentTemplate(null) { Id = 1, SkillId = MissingSkillId, SkillSelf = true, BuffId = BuffId };

        await Assert.That(() => quest.UseSkillAndBuff(component)).ThrowsNothing();

        _buffs.AddBuff(Any<Buff>(), Any<uint>(), Any<int>()).WasCalled(Times.Once);
    }

    [Test]
    public async Task UseSkillAndBuff_MissingSkill_DoesNotCastSkill()
    {
        var owner = new SkillRecordingOwner { Buffs = _buffs.Object };
        var quest = CreateQuest(owner);
        var component = new QuestComponentTemplate(null) { Id = 1, SkillId = MissingSkillId, SkillSelf = true };

        quest.UseSkillAndBuff(component);

        await Assert.That(owner.UsedSkills).IsEmpty();
    }

    [Test]
    public async Task UseSkillAndBuff_ExistingSkill_CastsSkillOnOwner()
    {
        var owner = new SkillRecordingOwner { Buffs = _buffs.Object };
        var quest = CreateQuest(owner);
        var component = new QuestComponentTemplate(null) { Id = 1, SkillId = ExistingSkillId, SkillSelf = true, BuffId = BuffId };

        quest.UseSkillAndBuff(component);

        await Assert.That(owner.UsedSkills.Count).IsEqualTo(1);
        await Assert.That(owner.UsedSkills[0].SkillId).IsEqualTo(ExistingSkillId);
        await Assert.That(owner.UsedSkills[0].Target).IsSameReferenceAs(owner);
        _buffs.AddBuff(Any<Buff>(), Any<uint>(), Any<int>()).WasCalled(Times.Once);
    }

    private Quest CreateQuest(ICharacter owner)
    {
        return new Quest(
            null,
            owner,
            Mock.Of<IQuestManager>().Object,
            Mock.Of<ITaskManager>().Object,
            _skillManager.Object,
            Mock.Of<IExpressTextManager>().Object,
            Mock.Of<IWorldManager>().Object)
        { TemplateId = 2474 };
    }

    private class QuestOwner : Character
    {
        public QuestOwner() : base(null)
        {
        }

        public override void BroadcastPacket(GamePacket packet, bool self)
        {
        }
    }

    private sealed class SkillRecordingOwner : QuestOwner
    {
        public List<(uint SkillId, IUnit Target)> UsedSkills { get; } = [];

        public override SkillResult UseSkill(uint skillId, IUnit target)
        {
            UsedSkills.Add((skillId, target));
            return SkillResult.Success;
        }
    }
}
