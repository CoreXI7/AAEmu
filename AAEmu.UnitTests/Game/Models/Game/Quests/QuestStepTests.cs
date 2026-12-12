using System.Reflection;

using AAEmu.Commons.Utils;
using AAEmu.Game.Core.Managers;
using AAEmu.Game.Core.Managers.World;
using AAEmu.Game.Core.Network.Game;
using AAEmu.Game.GameData;
using AAEmu.Game.Models.Game.Char;
using AAEmu.Game.Models.Game.Quests;
using AAEmu.Game.Models.Game.Quests.Acts;
using AAEmu.Game.Models.Game.Quests.Static;
using AAEmu.Game.Models.Game.Quests.Templates;
using AAEmu.Game.Models.Game.Units;

namespace AAEmu.UnitTests.Game.Models.Game.Quests;

/// <summary>
/// LetItDone quests are normally pushed past their Progress step by the report act of their Ready step.
/// Quests without a Ready step whose Reward step holds a QuestActConAutoComplete (3419, 4967, 1086) have no
/// report act, so they must finish on their own once all objectives reach 100%.
/// </summary>
[NotInParallel]
public class QuestStepTests
{
    private const int ObjectiveCount = 4;

    private readonly List<(FieldInfo Field, object Previous)> _swappedSingletons = [];
    private uint _nextComponentId = 10;

    [Before(Test)]
    public void Setup()
    {
        // QuestComponent asks QuestManager for its act templates; the acts are added by the tests instead.
        UseSingleton(new QuestManager(Mock.Of<ITaskManager>().Object, Mock.Of<IZoneManager>().Object));

        // No quest component has unit requirements, so every component is active.
        var unitRequirements = new UnitRequirementsGameData();
        var requirementsByOwnerType = typeof(UnitRequirementsGameData).GetProperty("_unitReqsByOwnerType", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingMemberException(nameof(UnitRequirementsGameData), "_unitReqsByOwnerType");
        requirementsByOwnerType.SetValue(unitRequirements, new Dictionary<string, List<UnitReqs>> { ["QuestComponent"] = [] });
        UseSingleton(unitRequirements);
    }

    [After(Test)]
    public void Teardown()
    {
        for (var i = _swappedSingletons.Count - 1; i >= 0; i--)
            _swappedSingletons[i].Field.SetValue(null, _swappedSingletons[i].Previous);
        _swappedSingletons.Clear();
    }

    [Test]
    public async Task RunComponents_LetItDoneAutoCompleteWithoutReadyStep_CompletesAtFullObjectives()
    {
        var quest = CreateLetItDoneQuest(hasReadyStep: false, rewardHasAutoComplete: true, objective: ObjectiveCount);

        var result = quest.QuestSteps[QuestComponentKind.Progress].RunComponents();

        await Assert.That(result).IsTrue();
        await Assert.That(quest.Status).IsEqualTo(QuestStatus.Ready);
    }

    [Test]
    public async Task RunComponents_LetItDoneAutoCompleteWithoutReadyStep_WaitsBelowFullObjectives()
    {
        // 3 of 4 is CanEarlyComplete for a LetItDone quest, which is not enough to finish by itself
        var quest = CreateLetItDoneQuest(hasReadyStep: false, rewardHasAutoComplete: true, objective: ObjectiveCount - 1);

        var result = quest.QuestSteps[QuestComponentKind.Progress].RunComponents();

        await Assert.That(result).IsFalse();
        await Assert.That(quest.Status).IsEqualTo(QuestStatus.Progress);
    }

    [Test]
    public async Task RunComponents_LetItDoneWithReadyStep_KeepsWaitingForReport()
    {
        var quest = CreateLetItDoneQuest(hasReadyStep: true, rewardHasAutoComplete: true, objective: ObjectiveCount);

        var result = quest.QuestSteps[QuestComponentKind.Progress].RunComponents();

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task RunComponents_LetItDoneRewardWithoutAutoComplete_KeepsWaitingForReport()
    {
        var quest = CreateLetItDoneQuest(hasReadyStep: false, rewardHasAutoComplete: false, objective: ObjectiveCount);

        var result = quest.QuestSteps[QuestComponentKind.Progress].RunComponents();

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task RunCurrentStep_LetItDoneAutoCompleteWithoutReadyStep_MovesToRewardStep()
    {
        var quest = CreateLetItDoneQuest(hasReadyStep: false, rewardHasAutoComplete: true, objective: ObjectiveCount);

        var result = quest.RunCurrentStep();

        await Assert.That(result).IsTrue();
        await Assert.That(quest.Step).IsEqualTo(QuestComponentKind.Reward);
    }

    private Quest CreateLetItDoneQuest(bool hasReadyStep, bool rewardHasAutoComplete, int objective)
    {
        var template = Mock.Of<IQuestTemplate>();
        template.Id.Returns(3419u);
        template.LetItDone.Returns(true);
        template.Components.Returns(new Dictionary<uint, QuestComponentTemplate>());

        var quest = new Quest(
            template.Object,
            new QuestOwner(),
            Mock.Of<IQuestManager>().Object,
            Mock.Of<ITaskManager>().Object,
            Mock.Of<ISkillManager>().Object,
            Mock.Of<IExpressTextManager>().Object,
            Mock.Of<IWorldManager>().Object);
        quest.Step = QuestComponentKind.Progress; // set before the steps exist, so no step gets initialized here
        quest.Status = QuestStatus.Progress;

        AddStep(quest, QuestComponentKind.Progress, component => new QuestActObjMonsterHunt(component)
        {
            ActId = 1,
            Count = ObjectiveCount,
            ThisComponentObjectiveIndex = 0
        });
        if (hasReadyStep)
            AddStep(quest, QuestComponentKind.Ready, component => new QuestActConReportNpc(component) { ActId = 2 });
        AddStep(quest, QuestComponentKind.Reward, component => rewardHasAutoComplete
            ? new QuestActConAutoComplete(component) { ActId = 3 }
            : new QuestActSupplyExp(component) { ActId = 3 });

        quest.Objectives[0] = objective;
        return quest;
    }

    private void AddStep(Quest quest, QuestComponentKind kind, Func<QuestComponentTemplate, QuestActTemplate> createAct)
    {
        var step = new QuestStep(kind, quest);
        var componentTemplate = new QuestComponentTemplate(null) { Id = _nextComponentId++, KindId = kind };
        var component = new QuestComponent(step, componentTemplate);
        component.Acts.Add(new QuestAct(component, createAct(componentTemplate)));
        step.Components.Add(componentTemplate.Id, component);
        quest.QuestSteps.Add(kind, step);
    }

    private void UseSingleton<T>(T instance) where T : class
    {
        var field = typeof(Singleton<T>).GetField("s_instance", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(typeof(Singleton<T>).FullName, "s_instance");
        _swappedSingletons.Add((field, field.GetValue(null)));
        field.SetValue(null, instance);
    }

    private sealed class QuestOwner : Character
    {
        public QuestOwner() : base(null)
        {
        }

        public override void BroadcastPacket(GamePacket packet, bool self)
        {
        }
    }
}
