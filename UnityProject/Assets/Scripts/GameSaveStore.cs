using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class TravelFailureState
{
    public string puzzleId;
    public int count;
}

[Serializable]
public sealed class GameSnapshot
{
    public int version = 2;
    public string savedAtUtc;
    public string sceneName;
    public StoryStage stage;
    public int year;
    public Vector3 playerPosition;
    public Vector3 cameraPosition;
    public string[] flags;
    public string[] itemIds;
    public TravelFailureState[] travelFailures;
    public bool backgroundMusicPlaying;
}

public static class GameSaveStore
{
    public static GameSnapshot PendingRestore { get; private set; }
    public static bool IsRestoring => PendingRestore != null;
    public static string AutoSavePath => Path.Combine(Application.persistentDataPath, "autosave_v2.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => PendingRestore = null;

    public static void PrepareRestore(GameSnapshot snapshot) => PendingRestore = snapshot;
    public static void CompleteRestore() => PendingRestore = null;

    public static bool IsValid(GameSnapshot snapshot, GameSaveCatalog catalog,
        Func<string, bool> sceneAvailable)
    {
        if (snapshot == null || snapshot.version != 2 ||
            !Enum.IsDefined(typeof(StoryStage), snapshot.stage) || snapshot.year < 1 ||
            snapshot.year > 9999 || string.IsNullOrWhiteSpace(snapshot.sceneName) ||
            !DateTime.TryParse(snapshot.savedAtUtc, out _) ||
            sceneAvailable == null || !sceneAvailable(snapshot.sceneName) ||
            !Finite(snapshot.playerPosition) || !Finite(snapshot.cameraPosition) ||
            snapshot.flags == null || snapshot.travelFailures == null || catalog == null ||
            !catalog.TryResolve(snapshot.itemIds, out _)) return false;
        var flags = new HashSet<string>(StringComparer.Ordinal);
        foreach (string flag in snapshot.flags)
            if (string.IsNullOrWhiteSpace(flag) || !flags.Add(flag)) return false;
        var puzzles = new HashSet<string>(StringComparer.Ordinal);
        foreach (TravelFailureState failure in snapshot.travelFailures)
            if (failure == null || string.IsNullOrWhiteSpace(failure.puzzleId) ||
                failure.count < 0 || !puzzles.Add(failure.puzzleId)) return false;
        return true;
    }

    private static bool Finite(Vector3 value) =>
        !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
        !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
        !float.IsNaN(value.z) && !float.IsInfinity(value.z);

    public static bool TryRead(string path, GameSaveCatalog catalog,
        Func<string, bool> sceneAvailable, out GameSnapshot snapshot)
    {
        foreach (string candidate in new[] { path, path + ".bak" })
        {
            try
            {
                if (!File.Exists(candidate)) continue;
                GameSnapshot loaded = JsonUtility.FromJson<GameSnapshot>(File.ReadAllText(candidate));
                if (!IsValid(loaded, catalog, sceneAvailable)) continue;
                snapshot = loaded;
                return true;
            }
            catch (Exception exception) when (exception is IOException ||
                exception is UnauthorizedAccessException || exception is ArgumentException) { }
        }
        snapshot = null;
        return false;
    }

    public static void WriteAtomic(string path, GameSnapshot snapshot)
    {
        WriteAtomicJson(path, JsonUtility.ToJson(snapshot, true));
    }

    // JSON is prepared on Unity's main thread; this method only performs file IO.
    public static void WriteAtomicJson(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporary = path + ".tmp";
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
        else File.Move(temporary, path);
    }
}
