using UnityEngine;
using System.Collections.Generic;
using System.Text;

public class ClueSystemPhase1Tester : MonoBehaviour
{
    [Header("=== TEST MODE SWITCH (set FALSE for production) ===")]
    [SerializeField] private bool enableTestMode = false;

    private int _pass;
    private int _fail;
    private int _eventFiredCount;
    private int _logErrorCountDuringTest;
    private readonly List<string> _recentErrors = new List<string>();
    private readonly StringBuilder _sb = new StringBuilder();

    public string RunTests()
    {
        _sb.Clear();
        _pass = 0; _fail = 0;
        _logErrorCountDuringTest = 0;
        _recentErrors.Clear();
        Application.logMessageReceived += OnLogMessage;
        RunAllTests();
        Application.logMessageReceived -= OnLogMessage;
        _sb.AppendLine();
        _sb.AppendLine($"===== PHASE 1 TEST SUMMARY: {_pass} PASS / {_fail} FAIL =====");
        _sb.AppendLine();
        if (_fail > 0)
        {
            _sb.AppendLine("ERRORS encountered during tests:");
            foreach (var e in _recentErrors) _sb.AppendLine($"  [ERR] {e}");
        }
        var result = _sb.ToString();
        Debug.Log(result);
        return result;
    }

    void Start() { if (enableTestMode) RunTests(); }

    void OnLogMessage(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Assert)
        {
            _logErrorCountDuringTest++;
            _recentErrors.Add(condition);
        }
    }

    void Log(string msg) => _sb.AppendLine(msg);

    void RunAllTests()
    {
        Log("========== CLUE SYSTEM PHASE 1 TESTS START ==========");
        ClueManager.EnsureInstance();

        Test1_RegisterThreeClues();
        Test2_QueryById();
        Test3_QueryNonexistentId();
        Test4_ObtainThenCheckState();
        Test5_DuplicateObtain();
        Test6_GetObtainedConfigs();
        Test7_RegisterDuplicateIdDifferentConfig();
        Test8_RegisterSameConfigTwice();
        Test9_EventOnlyFiresOnce();
        Test10_NormalAndRedHerringBothObtain();
    }

    ClueData MakeClue(string id, string name, bool redHerring = false, int order = 0)
    {
        var c = ScriptableObject.CreateInstance<ClueData>();
        c.clueId = id;
        c.displayName = name;
        c.description = $"Desc of {id}";
        c.sortOrder = order;
        c.isRedHerring = redHerring;
        c.hideFlags = HideFlags.HideAndDontSave;
        return c;
    }

    void Expect(bool cond, string name)
    {
        if (cond) { _pass++; Log($"  [PASS] {name}"); }
        else { _fail++; Log($"  [FAIL] {name}"); }
    }

    void ExpectErrorsLogged(int expectedCount, string name)
    {
        int actual = _logErrorCountDuringTest;
        if (actual == expectedCount) { _pass++; Log($"  [PASS] {name} (got {actual} expected)"); }
        else { _fail++; Log($"  [FAIL] {name} (got {actual}, expected {expectedCount})"); }
        _logErrorCountDuringTest = 0;
    }

    void ResetState() => ClueManager.Instance.ResetRuntimeStates();

    void ClearConfigs()
    {
        var field = typeof(ClueManager).GetField("_configs",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var dict = (Dictionary<string, ClueData>)field.GetValue(ClueManager.Instance);
        dict.Clear();
    }

    void Test1_RegisterThreeClues()
    {
        Log("--- Test 1: Register C01, C02, C03 ---");
        ClearConfigs(); ResetState();
        var list = new List<ClueData> { MakeClue("C01", "日记"), MakeClue("C02", "日历便签"), MakeClue("C03", "母亲照片") };
        ClueManager.Instance.RegisterConfigs(list);
        Expect(ClueManager.Instance.Configs.Count == 3, "3 clues registered");
        Expect(ClueManager.Instance.Configs.ContainsKey("C01"), "C01 present");
        Expect(ClueManager.Instance.Configs.ContainsKey("C02"), "C02 present");
        Expect(ClueManager.Instance.Configs.ContainsKey("C03"), "C03 present");
    }

    void Test2_QueryById()
    {
        Log("--- Test 2: Query by ID ---");
        Expect(ClueManager.Instance.TryGetConfig("C01", out var cfg1), "C01 found");
        Expect(cfg1 != null && cfg1.displayName == "日记", "C01 displayName correct");
        Expect(ClueManager.Instance.TryGetConfig("C02", out var cfg2), "C02 found");
        Expect(cfg2 != null && cfg2.displayName == "日历便签", "C02 displayName correct");
    }

    void Test3_QueryNonexistentId()
    {
        Log("--- Test 3: Query nonexistent ID ---");
        Expect(!ClueManager.Instance.TryGetConfig("C999", out var cfg), "C999 not found (TryGetConfig returns false)");
        Expect(cfg == null, "C999 out var is null");
    }

    void Test4_ObtainThenCheckState()
    {
        Log("--- Test 4: Obtain C01, check state ---");
        ResetState();
        bool obtained = ClueManager.Instance.ObtainClue("C01", "TestSource");
        Expect(obtained, "ObtainClue returns true on first obtain");
        Expect(ClueManager.Instance.IsObtained("C01"), "C01 IsObtained == true");
        Expect(!ClueManager.Instance.IsObtained("C02"), "C02 not obtained");
        Expect(!ClueManager.Instance.IsObtained("C999"), "Nonexistent ID IsObtained == false");
    }

    void Test5_DuplicateObtain()
    {
        Log("--- Test 5: Duplicate obtain C01 ---");
        _logErrorCountDuringTest = 0;
        bool second = ClueManager.Instance.ObtainClue("C01", "TestSource2");
        Expect(!second, "Second ObtainClue returns false");
        Expect(ClueManager.Instance.IsObtained("C01"), "C01 still obtained after second call");
        ExpectErrorsLogged(0, "No Error logged on duplicate obtain");
    }

    void Test6_GetObtainedConfigs()
    {
        Log("--- Test 6: GetObtainedConfigs batch query ---");
        ClearConfigs(); ResetState();
        ClueManager.Instance.RegisterConfig(MakeClue("C01", "日记", order: 1));
        ClueManager.Instance.RegisterConfig(MakeClue("C03", "母亲照片", order: 2));
        ClueManager.Instance.RegisterConfig(MakeClue("C02", "日历便签", order: 3));
        ClueManager.Instance.ObtainClue("C03");
        ClueManager.Instance.ObtainClue("C01");
        var obtained = ClueManager.Instance.GetObtainedConfigs();
        Expect(obtained.Count == 2, "2 obtained in list");
        Expect(obtained[0].clueId == "C01", "sorted by sortOrder — C01 (order=1) first");
        Expect(obtained[1].clueId == "C03", "C03 (order=2) second");
    }

    void Test7_RegisterDuplicateIdDifferentConfig()
    {
        Log("--- Test 7: Register duplicate ID with DIFFERENT config → must Error ---");
        ClearConfigs(); ResetState();
        _logErrorCountDuringTest = 0;
        var a = MakeClue("C01", "Config A");
        var b = MakeClue("C01", "Config B DIFFERENT");
        ClueManager.Instance.RegisterConfig(a);
        ClueManager.Instance.RegisterConfig(b);
        Expect(ClueManager.Instance.Configs.Count == 1, "Only 1 config stored (second discarded)");
        Expect(ClueManager.Instance.TryGetConfig("C01", out var stored) && stored.displayName == "Config A",
            "Original config A kept, B discarded");
        ExpectErrorsLogged(1, "Exactly 1 Error logged for duplicate ID + different config");
    }

    void Test8_RegisterSameConfigTwice()
    {
        Log("--- Test 8: Register SAME config object twice → Warning only, no Error ---");
        ClearConfigs(); ResetState();
        _logErrorCountDuringTest = 0;
        var same = MakeClue("C01", "SameObject");
        ClueManager.Instance.RegisterConfig(same);
        ClueManager.Instance.RegisterConfig(same);
        Expect(ClueManager.Instance.Configs.Count == 1, "Still 1 config after same-object double register");
        ExpectErrorsLogged(0, "No Error logged for same-object double register");
    }

    void Test9_EventOnlyFiresOnce()
    {
        Log("--- Test 9: OnClueObtained only fires on FIRST obtain ---");
        ResetState(); ClearConfigs();
        var cfg = MakeClue("C01", "EventTest");
        ClueManager.Instance.RegisterConfig(cfg);
        _eventFiredCount = 0;
        ClueManager.Instance.OnClueObtained.AddListener(c => _eventFiredCount++);
        ClueManager.Instance.ObtainClue("C01");
        int afterFirst = _eventFiredCount;
        ClueManager.Instance.ObtainClue("C01");
        int afterSecond = _eventFiredCount;
        ClueManager.Instance.OnClueObtained.RemoveAllListeners();
        Expect(afterFirst == 1, "Event fired exactly once on first obtain");
        Expect(afterSecond == 1, "Event NOT fired on second obtain (count still 1)");
    }

    void Test10_NormalAndRedHerringBothObtain()
    {
        Log("--- Test 10: Normal + RedHerring both obtain independently ---");
        ClearConfigs(); ResetState();
        var normal = MakeClue("C_NORMAL", "普通线索", redHerring: false);
        var red = MakeClue("C_RED", "关键线索(红鲱鱼)", redHerring: true);
        ClueManager.Instance.RegisterConfig(normal);
        ClueManager.Instance.RegisterConfig(red);
        bool ok1 = ClueManager.Instance.ObtainClue("C_NORMAL");
        bool ok2 = ClueManager.Instance.ObtainClue("C_RED");
        Expect(ok1, "Normal clue obtains OK");
        Expect(ok2, "Red herring clue obtains OK");
        Expect(ClueManager.Instance.IsObtained("C_NORMAL"), "Normal obtained state true");
        Expect(ClueManager.Instance.IsObtained("C_RED"), "Red herring obtained state true");
        Expect(ClueManager.Instance.Configs["C_NORMAL"].isRedHerring == false, "Normal isRedHerring flag correct");
        Expect(ClueManager.Instance.Configs["C_RED"].isRedHerring == true, "Red herring isRedHerring flag correct");
    }
}
