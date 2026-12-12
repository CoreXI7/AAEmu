using AAEmu.Game.Core.Managers;
using AAEmu.Game.Core.Managers.World;
using AAEmu.Game.Models.Game.Char;
using AAEmu.Game.Models.Game.Quests;
using AAEmu.Game.Models.Game.Quests.Acts;
using AAEmu.Game.Models.Game.Quests.Static;
using AAEmu.Game.Models.Game.Quests.Templates;
using AAEmu.Game.Models.Tasks.Quests;
using Microsoft.Data.Sqlite;

namespace AAEmu.UnitTests.Game.Core.Managers;

public class QuestManagerTests
{
    private static QuestManager CreateManager(ITaskManager taskManager = null, IZoneManager zoneManager = null)
    {
        return new QuestManager(
            taskManager ?? Mock.Of<ITaskManager>().Object,
            zoneManager ?? Mock.Of<IZoneManager>().Object);
    }

    #region Existing Tests

    [Test]
    public async Task GetTemplate_BeforeLoad_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetTemplate(999);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task AddQuestTimer_CallsTaskManagerSchedule()
    {
        var mockTaskManager = Mock.Of<ITaskManager>();
        mockTaskManager
            .Schedule(Any<AAEmu.Game.Models.Tasks.Task>(), Any<TimeSpan?>(), Any<TimeSpan?>(), Any<int>())
            .Returns(true);

        var manager = CreateManager(taskManager: mockTaskManager.Object);

        var mockOwner = Mock.Of<ICharacter>();
        mockOwner.Id.Returns(1u);

        var quest = new Quest(
            null,
            mockOwner.Object,
            Mock.Of<IQuestManager>().Object,
            Mock.Of<ITaskManager>().Object,
            Mock.Of<ISkillManager>().Object,
            Mock.Of<IExpressTextManager>().Object,
            Mock.Of<IWorldManager>().Object)
        { TemplateId = 42u };

        var result = manager.AddQuestTimer(mockOwner.Object, quest, 60_000);

        await Assert.That(result).IsTrue();
        mockTaskManager
            .Schedule(Any<AAEmu.Game.Models.Tasks.Task>(), Any<TimeSpan?>(), Any<TimeSpan?>(), Any<int>())
            .WasCalled(Times.Once);
    }

    #endregion

    #region GetTemplate Tests

    [Test]
    public async Task GetTemplate_WithNonExistentId_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetTemplate(9999);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task GetTemplate_WithZeroId_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetTemplate(0);

        await Assert.That(result).IsNull();
    }

    #endregion

    #region GetSupplies Tests

    [Test]
    public async Task GetSupplies_WithNonExistentLevel_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetSupplies(100);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task GetSupplies_WithZeroLevel_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetSupplies(0);

        await Assert.That(result).IsNull();
    }

    #endregion

    #region GetActsInComponent Tests

    [Test]
    public async Task GetActsInComponent_WithNonExistentComponentId_ReturnsEmptyList()
    {
        var manager = CreateManager();

        var result = manager.GetActsInComponent(9999);

        await Assert.That(result).IsNotNull();
        await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GetActsInComponent_WithZeroId_ReturnsEmptyList()
    {
        var manager = CreateManager();

        var result = manager.GetActsInComponent(0);

        await Assert.That(result).IsNotNull();
        await Assert.That(result).IsEmpty();
    }

    #endregion

    #region GetActTemplate Tests

    [Test]
    public async Task GetActTemplate_WithNonExistentId_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetActTemplate(9999, "QuestActObjMonsterHunt");

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task GetActTemplate_WithNonExistentType_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetActTemplate(1, "NonExistentType");

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task GetActTemplate_WithZeroIdAndValidType_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetActTemplate(0, "QuestActObjMonsterHunt");

        await Assert.That(result).IsNull();
    }

    [Test]
    public void GetActTemplate_WithNullType_ThrowsArgumentNullException()
    {
        var manager = CreateManager();

        Assert.Throws<ArgumentNullException>(() => manager.GetActTemplate(1, null!));
    }

    #endregion

    #region CheckGroupItem Tests

    [Test]
    public async Task CheckGroupItem_WithNonExistentGroupId_ReturnsFalse()
    {
        var manager = CreateManager();

        var result = manager.CheckGroupItem(9999, 1);

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task CheckGroupItem_WithZeroGroupId_ReturnsFalse()
    {
        var manager = CreateManager();

        var result = manager.CheckGroupItem(0, 1);

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task CheckGroupItem_WithNonExistentItemId_ReturnsFalse()
    {
        var manager = CreateManager();

        var result = manager.CheckGroupItem(1, 9999);

        await Assert.That(result).IsFalse();
    }

    #endregion

    #region CheckGroupNpc Tests

    [Test]
    public async Task CheckGroupNpc_WithNonExistentGroupId_ReturnsFalse()
    {
        var manager = CreateManager();

        var result = manager.CheckGroupNpc(9999, 1);

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task CheckGroupNpc_WithZeroGroupId_ReturnsFalse()
    {
        var manager = CreateManager();

        var result = manager.CheckGroupNpc(0, 1);

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task CheckGroupNpc_WithNonExistentNpcId_ReturnsFalse()
    {
        var manager = CreateManager();

        var result = manager.CheckGroupNpc(1, 9999);

        await Assert.That(result).IsFalse();
    }

    #endregion

    #region RemoveQuestTimer Tests

    [Test]
    public async Task RemoveQuestTimer_WithNonExistentOwnerId_ReturnsZero()
    {
        var manager = CreateManager();

        var result = manager.RemoveQuestTimer(9999, 1);

        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    public async Task RemoveQuestTimer_WithZeroQuestIdAndNonExistentOwner_ReturnsZero()
    {
        var manager = CreateManager();

        var result = manager.RemoveQuestTimer(9999, 0);

        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    public async Task RemoveQuestTimer_WithNonExistentQuestId_ReturnsZero()
    {
        var manager = CreateManager();

        var result = manager.RemoveQuestTimer(1, 9999);

        await Assert.That(result).IsEqualTo(0);
    }

    #endregion

    #region GetGroupItems Tests

    [Test]
    public async Task GetGroupItems_WithNonExistentGroupId_ReturnsEmptyList()
    {
        var manager = CreateManager();

        var result = manager.GetGroupItems(9999);

        await Assert.That(result).IsNotNull();
        await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GetGroupItems_WithZeroGroupId_ReturnsEmptyList()
    {
        var manager = CreateManager();

        var result = manager.GetGroupItems(0);

        await Assert.That(result).IsNotNull();
        await Assert.That(result).IsEmpty();
    }

    #endregion

    #region GetComponent Tests

    [Test]
    public async Task GetComponent_WithNonExistentComponentId_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetComponent(9999);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task GetComponent_WithZeroId_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetComponent(0);

        await Assert.That(result).IsNull();
    }

    #endregion

    #region FailQuest Tests

    // Note: FailQuest throws NullReferenceException when owner is null,
    // not ArgumentNullException as might be expected

    #endregion

    #region EnqueueEvaluation Tests

    [Test]
    public void EnqueueEvaluation_WithValidQuest_SchedulesTask()
    {
        var mockTaskManager = Mock.Of<ITaskManager>();
        mockTaskManager
            .Schedule(Any<AAEmu.Game.Models.Tasks.Task>(), Any<TimeSpan?>(), Any<TimeSpan?>(), Any<int>())
            .Returns(true);

        var manager = CreateManager(taskManager: mockTaskManager.Object);
        var mockOwner = Mock.Of<ICharacter>();
        mockOwner.Id.Returns(1u);
        mockOwner.Name.Returns("TestPlayer");

        // Use null template to avoid CreateQuestSteps complexity
        var quest = new Quest(
            null,
            mockOwner.Object,
            Mock.Of<IQuestManager>().Object,
            Mock.Of<ITaskManager>().Object,
            Mock.Of<ISkillManager>().Object,
            Mock.Of<IExpressTextManager>().Object,
            Mock.Of<IWorldManager>().Object)
        { TemplateId = 42u };

        manager.EnqueueEvaluation(quest);

        mockTaskManager
            .Schedule(Any<AAEmu.Game.Models.Tasks.Task>(), Any<TimeSpan?>(), Any<TimeSpan?>(), Any<int>())
            .WasCalled(Times.Once);
    }

    #endregion

    #region Quest Timeout Task Management Tests

    [Test]
    public async Task AddQuestTimer_ExistingTimer_ReturnsFalse()
    {
        var mockTaskManager = Mock.Of<ITaskManager>();
        mockTaskManager
            .Schedule(Any<AAEmu.Game.Models.Tasks.Task>(), Any<TimeSpan?>(), Any<TimeSpan?>(), Any<int>())
            .Returns(true);

        var manager = CreateManager(taskManager: mockTaskManager.Object);

        var mockOwner = Mock.Of<ICharacter>();
        mockOwner.Id.Returns(1u);

        var quest = new Quest(
            null,
            mockOwner.Object,
            Mock.Of<IQuestManager>().Object,
            Mock.Of<ITaskManager>().Object,
            Mock.Of<ISkillManager>().Object,
            Mock.Of<IExpressTextManager>().Object,
            Mock.Of<IWorldManager>().Object)
        { TemplateId = 42u };

        // Add first timer
        var firstResult = manager.AddQuestTimer(mockOwner.Object, quest, 60_000);
        await Assert.That(firstResult).IsTrue();

        // Try to add second timer for same quest - should return false
        var secondResult = manager.AddQuestTimer(mockOwner.Object, quest, 60_000);
        await Assert.That(secondResult).IsFalse();
    }

    [Test]
    public async Task AddQuestTimer_WithZeroTime_SchedulesTask()
    {
        var mockTaskManager = Mock.Of<ITaskManager>();
        mockTaskManager
            .Schedule(Any<AAEmu.Game.Models.Tasks.Task>(), Any<TimeSpan?>(), Any<TimeSpan?>(), Any<int>())
            .Returns(true);

        var manager = CreateManager(taskManager: mockTaskManager.Object);

        var mockOwner = Mock.Of<ICharacter>();
        mockOwner.Id.Returns(1u);

        var quest = new Quest(
            null,
            mockOwner.Object,
            Mock.Of<IQuestManager>().Object,
            Mock.Of<ITaskManager>().Object,
            Mock.Of<ISkillManager>().Object,
            Mock.Of<IExpressTextManager>().Object,
            Mock.Of<IWorldManager>().Object)
        { TemplateId = 42u };

        var result = manager.AddQuestTimer(mockOwner.Object, quest, 0);

        await Assert.That(result).IsTrue();
        mockTaskManager
            .Schedule(Any<AAEmu.Game.Models.Tasks.Task>(), Any<TimeSpan?>(), Any<TimeSpan?>(), Any<int>())
            .WasCalled(Times.Once);
    }

    #endregion

    #region Edge Cases and Boundary Tests

    [Test]
    public async Task GetTemplate_WithMaxUIntId_ReturnsNull()
    {
        var manager = CreateManager();

        var result = manager.GetTemplate(uint.MaxValue);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task CheckGroupItem_WithMaxUIntIds_ReturnsFalse()
    {
        var manager = CreateManager();

        var result = manager.CheckGroupItem(uint.MaxValue, uint.MaxValue);

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task RemoveQuestTimer_WithMaxUIntIds_ReturnsZero()
    {
        var manager = CreateManager();

        var result = manager.RemoveQuestTimer(uint.MaxValue, uint.MaxValue);

        await Assert.That(result).IsEqualTo(0);
    }

    #endregion

    #region Quest Objective Types Tests

    [Test]
    public async Task GetActsInComponent_ReturnsListThatCanBeModified()
    {
        var manager = CreateManager();

        var result = manager.GetActsInComponent(1);

        await Assert.That(result).IsNotNull();
        // Should return a new empty list each time
        var result2 = manager.GetActsInComponent(1);
        await Assert.That(result2).IsNotSameReferenceAs(result);
    }

    #endregion

    #region Quest Timer Multiple Owners Tests

    [Test]
    public async Task AddQuestTimer_MultipleOwners_CreatesSeparateTimers()
    {
        var mockTaskManager = Mock.Of<ITaskManager>();
        mockTaskManager
            .Schedule(Any<AAEmu.Game.Models.Tasks.Task>(), Any<TimeSpan?>(), Any<TimeSpan?>(), Any<int>())
            .Returns(true);

        var manager = CreateManager(taskManager: mockTaskManager.Object);

        var mockOwner1 = Mock.Of<ICharacter>();
        mockOwner1.Id.Returns(1u);

        var mockOwner2 = Mock.Of<ICharacter>();
        mockOwner2.Id.Returns(2u);

        var quest1 = new Quest(
            null,
            mockOwner1.Object,
            Mock.Of<IQuestManager>().Object,
            Mock.Of<ITaskManager>().Object,
            Mock.Of<ISkillManager>().Object,
            Mock.Of<IExpressTextManager>().Object,
            Mock.Of<IWorldManager>().Object)
        { TemplateId = 42u };

        var quest2 = new Quest(
            null,
            mockOwner2.Object,
            Mock.Of<IQuestManager>().Object,
            Mock.Of<ITaskManager>().Object,
            Mock.Of<ISkillManager>().Object,
            Mock.Of<IExpressTextManager>().Object,
            Mock.Of<IWorldManager>().Object)
        { TemplateId = 42u };

        var result1 = manager.AddQuestTimer(mockOwner1.Object, quest1, 60_000);
        var result2 = manager.AddQuestTimer(mockOwner2.Object, quest2, 60_000);

        await Assert.That(result1).IsTrue();
        await Assert.That(result2).IsTrue();
    }

    // Note: RemoveQuestTimer with questId=0 has a dependency on TaskManager singleton
    // which requires DI setup. This test is skipped for unit testing.

    #endregion

    #region GetQuestIdFromStarterItem Tests

    private const uint StarterItemId = 30863;
    private const uint MappedQuestId = 6108;

    private static Dictionary<TKey, TValue> GetPrivateDictionary<TKey, TValue>(QuestManager manager, string fieldName)
    {
        var field = typeof(QuestManager).GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return (Dictionary<TKey, TValue>)field!.GetValue(manager);
    }

    /// <summary>
    /// QuestManager with the QuestActConAcceptItem lookup initialized (empty) like after Load()
    /// </summary>
    private static QuestManager CreateStarterItemManager()
    {
        var manager = CreateManager();
        GetPrivateDictionary<string, Dictionary<uint, QuestActTemplate>>(manager, "_actTemplatesByDetailType")
            .Add("QuestActConAcceptItem", new Dictionary<uint, QuestActTemplate>());
        return manager;
    }

    private static QuestTemplate AddQuest(QuestManager manager, uint questId)
    {
        var quest = new QuestTemplate { Id = questId };
        GetPrivateDictionary<uint, QuestTemplate>(manager, "_questTemplates").Add(questId, quest);
        return quest;
    }

    private static QuestComponentTemplate AddComponent(QuestTemplate quest, uint componentId, QuestComponentKind kind, params Func<QuestComponentTemplate, QuestActTemplate>[] acts)
    {
        var component = new QuestComponentTemplate(quest) { Id = componentId, KindId = kind };
        foreach (var createAct in acts)
            component.ActTemplates.Add(createAct(component));
        quest.Components.Add(componentId, component);
        return component;
    }

    private static void MapItemToQuest(QuestManager manager, uint itemId, uint questId)
    {
        GetPrivateDictionary<uint, uint>(manager, "_itemAcceptQuests").Add(itemId, questId);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_StartActAcceptsThisItem_ReturnsThatQuest()
    {
        var manager = CreateStarterItemManager();
        var quest = AddQuest(manager, 100);
        var component = AddComponent(quest, 1000, QuestComponentKind.Start,
            c => new QuestActConAcceptItem(c) { DetailId = 5000, ItemId = StarterItemId });
        GetPrivateDictionary<string, Dictionary<uint, QuestActTemplate>>(manager, "_actTemplatesByDetailType")["QuestActConAcceptItem"]
            .Add(5000, component.ActTemplates[0]);
        // A different item_accept_quests row must not override the quest found by the act
        AddComponent(AddQuest(manager, MappedQuestId), 2000, QuestComponentKind.Start);
        MapItemToQuest(manager, StarterItemId, MappedQuestId);

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(100u);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_NoAcceptItemActAndNoMapping_ReturnsZero()
    {
        var manager = CreateStarterItemManager();

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(0u);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_MappedQuestNotLoaded_ReturnsZero()
    {
        var manager = CreateStarterItemManager();
        MapItemToQuest(manager, StarterItemId, MappedQuestId);

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(0u);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_MappedQuestStartWithoutAcceptorCheck_ReturnsMappedQuest()
    {
        // Like 30863 -> 6108: Start has QuestActCheckTimer and QuestActConAcceptComponent only
        var manager = CreateStarterItemManager();
        var quest = AddQuest(manager, MappedQuestId);
        AddComponent(quest, 1000, QuestComponentKind.Start,
            c => new QuestActCheckTimer(c),
            c => new QuestActConAcceptComponent(c));
        MapItemToQuest(manager, StarterItemId, MappedQuestId);

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(MappedQuestId);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_MappedQuestStartComponentWithoutActs_ReturnsMappedQuest()
    {
        // Like 34767 -> 6621: the Start component has no acts
        var manager = CreateStarterItemManager();
        AddComponent(AddQuest(manager, MappedQuestId), 1000, QuestComponentKind.Start);
        MapItemToQuest(manager, StarterItemId, MappedQuestId);

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(MappedQuestId);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_MappedQuestStartNeedsNpc_ReturnsZero()
    {
        // Like 30339 -> 5685
        var manager = CreateStarterItemManager();
        AddComponent(AddQuest(manager, MappedQuestId), 1000, QuestComponentKind.Start,
            c => new QuestActConAcceptNpc(c));
        MapItemToQuest(manager, StarterItemId, MappedQuestId);

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(0u);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_MappedQuestStartNeedsOtherItem_ReturnsZero()
    {
        // Like 29837 -> 5402, whose Start wants item 28126
        var manager = CreateStarterItemManager();
        AddComponent(AddQuest(manager, MappedQuestId), 1000, QuestComponentKind.Start,
            c => new QuestActConAcceptItem(c) { ItemId = 28126 });
        MapItemToQuest(manager, StarterItemId, MappedQuestId);

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(0u);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_StartComponentHasItemGainForThisItemOrNpc_ReturnsMappedQuest()
    {
        // The acts of a Start component are OR checks, so the item act alone can pass
        var manager = CreateStarterItemManager();
        AddComponent(AddQuest(manager, MappedQuestId), 1000, QuestComponentKind.Start,
            c => new QuestActConAcceptItemGain(c) { ItemId = StarterItemId },
            c => new QuestActConAcceptNpc(c));
        MapItemToQuest(manager, StarterItemId, MappedQuestId);

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(MappedQuestId);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_OneOfTwoStartComponentsCanNeverPass_ReturnsZero()
    {
        // Every Start component must pass, so one impossible component blocks the quest
        var manager = CreateStarterItemManager();
        var quest = AddQuest(manager, MappedQuestId);
        AddComponent(quest, 1000, QuestComponentKind.Start,
            c => new QuestActConAcceptItemGain(c) { ItemId = StarterItemId });
        AddComponent(quest, 1001, QuestComponentKind.Start,
            c => new QuestActConAcceptNpc(c),
            c => new QuestActConAcceptSphere(c));
        MapItemToQuest(manager, StarterItemId, MappedQuestId);

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(0u);
    }

    [Test]
    public async Task GetQuestIdFromStarterItem_NpcActOutsideStartStep_ReturnsMappedQuest()
    {
        // Only the Start step is checked; an NPC in a later step does not block the quest
        var manager = CreateStarterItemManager();
        var quest = AddQuest(manager, MappedQuestId);
        AddComponent(quest, 1000, QuestComponentKind.Start,
            c => new QuestActConAcceptItem(c) { ItemId = StarterItemId });
        AddComponent(quest, 1001, QuestComponentKind.Ready,
            c => new QuestActConAcceptNpc(c));
        MapItemToQuest(manager, StarterItemId, MappedQuestId);

        var result = manager.GetQuestIdFromStarterItem(StarterItemId);

        await Assert.That(result).IsEqualTo(MappedQuestId);
    }

    [Test]
    public async Task LoadItemAcceptQuests_SameItemInTwoRows_KeepsFirstRow()
    {
        var manager = CreateManager();
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using (var command = connection.CreateCommand())
        {
            command.CommandText =
                "CREATE TABLE item_accept_quests (id INT, item_id INT, quest_id INT);" +
                "INSERT INTO item_accept_quests VALUES (1, 30863, 6108), (2, 30863, 28), (3, 34767, 6621);";
            command.ExecuteNonQuery();
        }

        typeof(QuestManager)
            .GetMethod("LoadItemAcceptQuests", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(manager, [connection]);

        var itemAcceptQuests = GetPrivateDictionary<uint, uint>(manager, "_itemAcceptQuests");
        await Assert.That(itemAcceptQuests.Count).IsEqualTo(2);
        await Assert.That(itemAcceptQuests[30863u]).IsEqualTo(6108u);
        await Assert.That(itemAcceptQuests[34767u]).IsEqualTo(6621u);
    }

    #endregion
}