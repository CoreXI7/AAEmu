using System.Reflection;

using AAEmu.Commons.Utils;
using AAEmu.Game.Core.Managers;
using AAEmu.Game.Core.Network.Game;
using AAEmu.Game.Core.Packets;
using AAEmu.Game.Models.Game.Skills;
using AAEmu.Game.Models.Game.Skills.Effects;
using AAEmu.Game.Models.Game.Skills.Plots;
using AAEmu.Game.Models.Game.Skills.Plots.Tree;
using AAEmu.Game.Models.Game.Skills.Plots.Type;
using AAEmu.Game.Models.Game.Skills.Templates;
using AAEmu.Game.Models.Game.Units;

namespace AAEmu.UnitTests.Game.Models.Game.Skills.Plots.Tree;

/// <summary>
/// Plot effects are queued and run later, but a Variable condition must see the plot variables written by
/// the SetVariable effects of the events before it (Fortuna Die, skill 24353 / plot 1368, rolls var[1] and
/// then picks the branch for the rolled value).
/// </summary>
[NotInParallel]
public class PlotTreeTests
{
    private const uint SetVariableEffectId = 1;
    private const uint BranchThreeEffectId = 3;
    private const uint BranchFiveEffectId = 5;
    private const int VariableIndex = 1;
    private const int OperationAdd = 1; // SetVariable: var += value
    private const int CompareEqual = 1; // PlotCondition Variable: ==

    private FieldInfo _skillInstanceField;
    private object _previousSkillManager;
    private RecordingEffect _branchThree;
    private RecordingEffect _branchFive;

    [Before(Test)]
    public void Setup()
    {
        _branchThree = new RecordingEffect { Id = BranchThreeEffectId };
        _branchFive = new RecordingEffect { Id = BranchFiveEffectId };

        var skillManager = new SkillManager(Mock.Of<IAnimationManager>().Object, Mock.Of<IPlotManager>().Object);
        InitializeEmptyCollections(skillManager);
        GetField(typeof(SkillManager), "_effects", BindingFlags.Instance).SetValue(skillManager,
            new Dictionary<string, Dictionary<uint, EffectTemplate>>
            {
                [nameof(SpecialEffect)] = new()
                {
                    // the real SetVariable special effect: var[1] += 3
                    [SetVariableEffectId] = new SpecialEffect
                    {
                        Id = SetVariableEffectId,
                        SpecialEffectTypeId = SpecialType.SetVariable,
                        Value1 = VariableIndex,
                        Value2 = 3,
                        Value3 = OperationAdd
                    }
                },
                [nameof(RecordingEffect)] = new()
                {
                    [BranchThreeEffectId] = _branchThree,
                    [BranchFiveEffectId] = _branchFive
                }
            });

        _skillInstanceField = GetField(typeof(Singleton<SkillManager>), "s_instance", BindingFlags.Static);
        _previousSkillManager = _skillInstanceField.GetValue(null);
        _skillInstanceField.SetValue(null, skillManager);
    }

    [After(Test)]
    public void Teardown()
    {
        _skillInstanceField.SetValue(null, _previousSkillManager);
    }

    [Test]
    public async Task ExecuteAsync_SetVariableBeforeVariableCondition_RunsOnlyMatchingBranch()
    {
        var caster = new TestUnit { ObjId = 1 };
        var skill = new Skill(new SkillTemplate { Id = 24353 });
        var state = new PlotState(caster, new SkillCasterUnit(caster.ObjId), caster, new SkillCastUnitTarget(caster.ObjId), null, skill);
        caster.ActivePlotState = state;
        skill.ActivePlotState = state;

        // root event adds 3 to var[1], its two children check var[1] == 3 and var[1] == 5
        var root = new PlotNode { Event = CreateEvent(1, nameof(SpecialEffect), SetVariableEffectId) };
        AddChild(root, CreateEvent(2, nameof(RecordingEffect), BranchThreeEffectId, variableEquals: 3));
        AddChild(root, CreateEvent(3, nameof(RecordingEffect), BranchFiveEffectId, variableEquals: 5));
        var tree = new PlotTree(1368) { RootNode = root };

        await tree.ExecuteAsync(state);

        // the SetVariable effect ran exactly once, even though it was run early for the condition check
        await Assert.That(state.Variables[VariableIndex]).IsEqualTo(3);
        await Assert.That(_branchThree.Targets.Count).IsEqualTo(1);
        await Assert.That(_branchThree.Targets[0]).IsSameReferenceAs(caster);
        await Assert.That(_branchFive.Targets).IsEmpty();
    }

    private static PlotEventTemplate CreateEvent(uint id, string effectType, uint effectId, int? variableEquals = null)
    {
        var plotEvent = new PlotEventTemplate
        {
            Id = id,
            PlotId = 1368,
            SourceUpdateMethodId = (uint)PlotSourceUpdateMethodType.OriginalSource,
            TargetUpdateMethodId = (uint)PlotTargetUpdateMethodType.OriginalSource
        };
        plotEvent.Effects.AddLast(new PlotEventEffect
        {
            ActualId = effectId,
            ActualType = effectType,
            SourceId = PlotEffectSource.OriginalSource,
            TargetId = PlotEffectTarget.OriginalSource
        });
        if (variableEquals.HasValue)
        {
            plotEvent.Conditions.AddLast(new PlotEventCondition
            {
                Condition = new PlotCondition
                {
                    Kind = PlotConditionType.Variable,
                    Param1 = VariableIndex,
                    Param2 = CompareEqual,
                    Param3 = variableEquals.Value
                },
                SourceId = PlotEffectSource.OriginalSource,
                TargetId = PlotEffectTarget.OriginalSource
            });
        }

        return plotEvent;
    }

    private static void AddChild(PlotNode parent, PlotEventTemplate childEvent)
    {
        var nextEvent = new PlotNextEvent { Event = childEvent };
        parent.Event.NextEvents.AddLast(nextEvent);
        parent.Children.Add(new PlotNode { Event = childEvent, Parent = parent, ParentNextEvent = nextEvent });
    }

    /// <summary>
    /// Gives every collection field that Load() would fill an empty collection
    /// </summary>
    private static void InitializeEmptyCollections(object target)
    {
        foreach (var field in target.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
        {
            if (field.GetValue(target) != null || !field.FieldType.IsGenericType)
                continue;
            var definition = field.FieldType.GetGenericTypeDefinition();
            if (definition == typeof(Dictionary<,>) || definition == typeof(List<>) || definition == typeof(HashSet<>))
                field.SetValue(target, Activator.CreateInstance(field.FieldType));
        }
    }

    private static FieldInfo GetField(Type type, string name, BindingFlags scope)
    {
        return type.GetField(name, scope | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(type.FullName, name);
    }

    private sealed class RecordingEffect : EffectTemplate
    {
        public List<BaseUnit> Targets { get; } = [];

        public override bool OnActionTime => false;

        public override void Apply(BaseUnit caster, SkillCaster casterObj, BaseUnit target, SkillCastTarget targetObj,
            CastAction castObj, EffectSource source, SkillObject skillObject, DateTime time,
            CompressedGamePackets packetBuilder = null)
        {
            Targets.Add(target);
        }
    }

    private sealed class TestUnit : Unit
    {
        public override void BroadcastPacket(GamePacket packet, bool self)
        {
        }
    }
}
