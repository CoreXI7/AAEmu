using System.Reflection;

using AAEmu.Commons.Utils;
using AAEmu.Game.Core.Managers;
using AAEmu.Game.Core.Managers.Id;
using AAEmu.Game.Core.Managers.UnitManagers;
using AAEmu.Game.Core.Managers.World;
using AAEmu.Game.Core.Network.Game;
using AAEmu.Game.Models.Game.Char;
using AAEmu.Game.Models.Game.DoodadObj;
using AAEmu.Game.Models.Game.DoodadObj.Funcs;
using AAEmu.Game.Models.Game.Skills.Templates;
using AAEmu.Game.Models.Game.World;
using AAEmu.Game.Models.Tasks.Doodads;

namespace AAEmu.UnitTests.Game.Models.Game.DoodadObj.Funcs;

/// <summary>
/// With UseOriginSource the area trigger is centred on the first doodad found near the caster, which can be
/// another doodad than the one running the Clout function. The delayed task must still advance or delete
/// the doodad that owns the Clout function.
/// </summary>
[NotInParallel]
public class DoodadFuncCloutTests
{
    private const uint StartPhase = 100;
    private const int NextPhase = 101;

    private readonly List<(FieldInfo Field, object Previous)> _swappedSingletons = [];
    private RecordingCharacter _caster;
    private RecordingDoodad _cloutOwner;
    private RecordingDoodad _nearbyDoodad;

    [Before(Test)]
    public void Setup()
    {
        var doodadManager = new DoodadManager(
            Mock.Of<IObjectIdManager>().Object,
            Mock.Of<IDoodadIdManager>().Object,
            Mock.Of<IItemManager>().Object,
            new Lazy<IHousingManager>(() => Mock.Of<IHousingManager>().Object),
            Mock.Of<ISusManager>().Object);
        SetField(doodadManager, "_funcsByGroups", new Dictionary<uint, List<DoodadFunc>>());
        SetField(doodadManager, "_phaseFuncs", new Dictionary<uint, List<DoodadPhaseFunc>>());

        var skillManager = new SkillManager(Mock.Of<IAnimationManager>().Object, Mock.Of<IPlotManager>().Object);
        SetField(skillManager, "_buffs", new Dictionary<uint, BuffTemplate>());

        var tickManager = Mock.Of<ITickManager>();
        tickManager.OnTick.Returns(new TickManager.TickEventHandler());

        UseSingleton(doodadManager);
        UseSingleton(skillManager);
        UseSingleton(CreateWorldManager());
        UseSingleton(new AreaTriggerManager());
        UseSingleton(new TaskManager(tickManager.Object));

        var worldTemplate = new WorldTemplate
        {
            CellX = 1,
            CellY = 1,
            ZoneKeyByRegions = new uint[WorldManager.SECTORS_PER_CELL, WorldManager.SECTORS_PER_CELL]
        };
        var world = new WorldInstance(worldTemplate, 1, true, 1);
        // This world has no runtime services for its finalizer to shut down.
        GC.SuppressFinalize(world);
        var region = new Region(world, 0, 0, 0);

        _caster = new RecordingCharacter { ObjId = 1, Region = region };
        _caster.Transform.Local.SetPosition(10f, 10f, 0f);

        // The other doodad is added to the region first, so GetAround() finds it before the Clout owner.
        _nearbyDoodad = CreateDoodad(2, 11f, 10f, region);
        _cloutOwner = CreateDoodad(3, 12f, 10f, region);
    }

    [After(Test)]
    public void Teardown()
    {
        for (var i = _swappedSingletons.Count - 1; i >= 0; i--)
            _swappedSingletons[i].Field.SetValue(null, _swappedSingletons[i].Previous);
        _swappedSingletons.Clear();
    }

    [Test]
    public async Task Use_UseOriginSourceWithOtherDoodadNearer_TaskMovesOwnDoodadToNextPhase()
    {
        var clout = CreateClout(NextPhase);

        clout.Use(_caster, _cloutOwner);
        var task = _cloutOwner.FuncTask as DoodadFuncCloutTask;
        await Assert.That(task).IsNotNull();
        task!.Execute();

        await Assert.That(_cloutOwner.FuncGroupId).IsEqualTo((uint)NextPhase);
        await Assert.That(_nearbyDoodad.FuncGroupId).IsEqualTo(StartPhase);
    }

    [Test]
    public async Task Use_UseOriginSourceWithOtherDoodadNearerAndNextPhaseMinusOne_TaskDeletesOwnDoodadOnly()
    {
        var clout = CreateClout(-1);

        clout.Use(_caster, _cloutOwner);
        var task = _cloutOwner.FuncTask as DoodadFuncCloutTask;
        await Assert.That(task).IsNotNull();
        task!.Execute();

        await Assert.That(_cloutOwner.DeleteCalls).IsEqualTo(1);
        await Assert.That(_nearbyDoodad.DeleteCalls).IsEqualTo(0);
    }

    private static DoodadFuncClout CreateClout(int nextPhase)
    {
        return new DoodadFuncClout
        {
            Duration = 1000,
            Tick = 500,
            NextPhase = nextPhase,
            UseOriginSource = true,
            Effects = []
        };
    }

    private static RecordingDoodad CreateDoodad(uint objId, float x, float y, Region region)
    {
        var doodad = new RecordingDoodad { ObjId = objId, FuncGroupId = StartPhase, Region = region };
        doodad.Transform.Local.SetPosition(x, y, 0f);
        region.AddObject(doodad);
        return doodad;
    }

    private static WorldManager CreateWorldManager()
    {
        return new WorldManager(
            Mock.Of<ITickManager>().Object,
            Mock.Of<IWorldIdManager>().Object,
            new Lazy<IZoneManager>(() => Mock.Of<IZoneManager>().Object),
            new Lazy<IIndunManager>(() => Mock.Of<IIndunManager>().Object),
            new Lazy<IFamilyManager>(() => Mock.Of<IFamilyManager>().Object));
    }

    private void UseSingleton<T>(T instance) where T : class
    {
        var field = GetField(typeof(Singleton<T>), "s_instance", BindingFlags.Static);
        _swappedSingletons.Add((field, field.GetValue(null)));
        field.SetValue(null, instance);
    }

    private static void SetField(object target, string name, object value)
    {
        GetField(target.GetType(), name, BindingFlags.Instance).SetValue(target, value);
    }

    private static FieldInfo GetField(Type type, string name, BindingFlags scope)
    {
        return type.GetField(name, scope | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(type.FullName, name);
    }

    private sealed class RecordingCharacter : Character
    {
        public RecordingCharacter() : base(null)
        {
        }

        public override void BroadcastPacket(GamePacket packet, bool self)
        {
        }
    }

    private sealed class RecordingDoodad : Doodad
    {
        public int DeleteCalls { get; private set; }

        public override void BroadcastPacket(GamePacket packet, bool self)
        {
        }

        public override void Delete()
        {
            DeleteCalls++;
        }
    }
}
