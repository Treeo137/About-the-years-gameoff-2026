using System;
using System.Collections.Generic;
using UnityEngine;

// References keep every saved Item ID resolvable in a player build, even when
// its original pickup scene has not been loaded yet.
public sealed class GameSaveCatalog : ScriptableObject
{
    public GameObject gameRootPrefab;
    public ItemData[] items;

    public static GameSaveCatalog Load() => Resources.Load<GameSaveCatalog>("GameSaveCatalog");

    public bool TryResolve(string[] ids, out List<ItemData> result)
    {
        result = new List<ItemData>();
        if (ids == null || ids.Length > InventoryModel.Capacity || items == null) return false;
        var lookup = new Dictionary<string, ItemData>(StringComparer.Ordinal);
        foreach (ItemData item in items)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.itemId) ||
                lookup.ContainsKey(item.itemId)) return false;
            lookup.Add(item.itemId, item);
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in ids)
        {
            if (string.IsNullOrWhiteSpace(id) || !seen.Add(id) ||
                !lookup.TryGetValue(id, out ItemData item)) return false;
            result.Add(item);
        }
        return true;
    }
}
