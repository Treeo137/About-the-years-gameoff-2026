using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryModel : MonoBehaviour
{
    public const int Capacity = 8;

    [Header("初始物品，合并后总容量为8")]
    [SerializeField]
    private List<ItemData> items =
        new List<ItemData>();

    [Header("旧信物列表：启动时自动合并，之后请留空")]
    [SerializeField]
    private List<ItemData> relics =
        new List<ItemData>();

    public event Action Changed;
    public event Action<ItemData> OnItemAcquired;

    private void Awake()
    {
        List<ItemData> initialItems = new List<ItemData>();

        initialItems.AddRange(items);
        initialItems.AddRange(relics);

        items.Clear();
        relics.Clear();

        foreach (ItemData item in initialItems)
        {
            if (item == null || Contains(item))
            {
                continue;
            }

            if (items.Count >= Capacity)
            {
                Debug.LogWarning(
                    "初始物品超过8件，多出的物品未加入。",
                    this
                );

                break;
            }

            items.Add(item);
        }

        if (GameSaveStore.PendingRestore != null)
        {
            GameSaveCatalog catalog = GameSaveCatalog.Load();
            if (catalog != null && catalog.TryResolve(
                GameSaveStore.PendingRestore.itemIds, out List<ItemData> restored))
                TryReplaceItems(restored);
        }
    }

    // Validate the entire batch before replacing anything. Changed fires once.
    public bool TryReplaceItems(IReadOnlyList<ItemData> replacement)
    {
        if (replacement == null || replacement.Count > Capacity) return false;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var next = new List<ItemData>();
        foreach (ItemData item in replacement)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.itemId) ||
                !ids.Add(item.itemId)) return false;
            next.Add(item);
        }
        items = next;
        relics.Clear();
        Changed?.Invoke();
        return true;
    }

    public ItemData GetItem(int index)
    {
        if (index < 0 || index >= items.Count)
        {
            return null;
        }

        return items[index];
    }

    public List<ItemData> GetAllItems()
    {
        // 返回副本，避免UI直接修改背包。
        return new List<ItemData>(items);
    }

    public bool Contains(ItemData target)
    {
        if (target == null)
        {
            return false;
        }

        foreach (ItemData item in items)
        {
            if (item == null)
            {
                continue;
            }

            if (item == target ||
                (!string.IsNullOrWhiteSpace(target.itemId) &&
                 item.itemId == target.itemId))
            {
                return true;
            }
        }

        return false;
    }

    public bool TryAdd(ItemData item)
    {
        if (item == null ||
            string.IsNullOrWhiteSpace(item.itemId))
        {
            Debug.LogWarning("物品没有有效的 Item ID。");
            return false;
        }

        if (Contains(item))
        {
            return false;
        }

        if (items.Count >= Capacity)
        {
            Debug.LogWarning("背包已满，最多容纳8件物品。");
            return false;
        }

        items.Add(item);
        Changed?.Invoke();
        if (!GameSaveStore.IsRestoring)
            OnItemAcquired?.Invoke(item);

        return true;
    }

    // 以下是旧接口兼容，不再按分类筛选。
    public ItemData GetItem(ItemCategory category, int index)
    {
        return GetItem(index);
    }

    public List<ItemData> GetCalendarRelics()
    {
        return GetAllItems();
    }

    public ItemData CalendarRelic => GetItem(0);
}
