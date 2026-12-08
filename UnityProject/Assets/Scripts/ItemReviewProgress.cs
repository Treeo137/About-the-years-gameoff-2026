using System;
using System.Collections.Generic;

public sealed class ItemReviewProgress
{
    private static readonly HashSet<string> TargetItemIds =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "key",
            "diary",
            "old_photo",
            "manga_book",
            "bookmark",
            "pink_bear",
            "folder",
            "old_newspaper"
        };

    private readonly HashSet<string> reviewedItemIds =
        new HashSet<string>(StringComparer.Ordinal);

    private HashSet<string> sessionTargets;

    public event Action<string> OnItemReviewed;

    public int ReviewedCount => reviewedItemIds.Count;
    public int TargetCount => sessionTargets?.Count ?? 0;
    public bool AllReviewed => TargetCount > 0 && ReviewedCount == TargetCount;

    internal static bool IsTargetItem(string itemId) => TargetItemIds.Contains(itemId);

    internal void BeginReview(IEnumerable<ItemData> ownedItems)
    {
        if (sessionTargets != null) return;

        sessionTargets = new HashSet<string>(StringComparer.Ordinal);
        foreach (ItemData item in ownedItems)
        {
            if (item != null && IsTargetItem(item.itemId))
                sessionTargets.Add(item.itemId);
        }
    }

    public bool IsReviewed(string itemId) => reviewedItemIds.Contains(itemId);

    public string[] ExportReviewedItemIds()
    {
        string[] itemIds = new string[reviewedItemIds.Count];
        reviewedItemIds.CopyTo(itemIds);
        Array.Sort(itemIds, StringComparer.Ordinal);
        return itemIds;
    }

    internal bool TryConfirmReview(InventoryModel inventory, ItemData item)
    {
        if (inventory == null || item == null)
        {
            return false;
        }

        string itemId = item.itemId;
        if (sessionTargets == null || !sessionTargets.Contains(itemId) ||
            !inventory.Contains(item) ||
            !reviewedItemIds.Add(itemId))
        {
            return false;
        }

        OnItemReviewed?.Invoke(itemId);
        return true;
    }
}
