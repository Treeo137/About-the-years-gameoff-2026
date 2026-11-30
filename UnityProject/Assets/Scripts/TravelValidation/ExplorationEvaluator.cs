using System.Collections.Generic;

public sealed class ExplorationEvaluator
{
    private readonly ITravelFlagReader flags;
    private readonly ITravelInventoryReader inventory;

    public ExplorationEvaluator(ITravelFlagReader flags, ITravelInventoryReader inventory)
    {
        this.flags = flags;
        this.inventory = inventory;
    }

    public ExplorationEvaluation Evaluate(ExplorationStageRule rule)
    {
        var missingFlags = new List<string>();
        var missingItems = new List<ItemData>();
        if (rule == null || flags == null || inventory == null)
            return new ExplorationEvaluation(false, false, missingFlags, missingItems);

        var checkedFlags = new HashSet<string>();
        if (rule.requiredFlags != null)
        {
            foreach (string flag in rule.requiredFlags)
            {
                if (string.IsNullOrWhiteSpace(flag) || !checkedFlags.Add(flag)) continue;
                if (!flags.HasFlag(flag)) missingFlags.Add(flag);
            }
        }

        bool itemsComplete = false;
        if (rule.checkItemCollection && rule.requiredItems != null && rule.requiredItems.Length > 0)
        {
            itemsComplete = true;
            var checkedItems = new HashSet<ItemData>();
            foreach (ItemData item in rule.requiredItems)
            {
                if (item == null || !checkedItems.Add(item)) continue;
                if (!inventory.Contains(item))
                {
                    itemsComplete = false;
                    missingItems.Add(item);
                }
            }
            if (checkedItems.Count == 0) itemsComplete = false;
        }

        return new ExplorationEvaluation(missingFlags.Count == 0, itemsComplete,
            missingFlags, missingItems);
    }
}
