public sealed class GameFlowFlagReader : ITravelFlagReader
{
    private readonly GameFlowController flow;
    public GameFlowFlagReader(GameFlowController flow) { this.flow = flow; }
    public bool HasFlag(string flag) { return flow != null && flow.HasFlag(flag); }
}

public sealed class InventoryItemReader : ITravelInventoryReader
{
    private readonly InventoryModel inventory;
    public InventoryItemReader(InventoryModel inventory) { this.inventory = inventory; }
    public bool Contains(ItemData item) { return inventory != null && inventory.Contains(item); }
}
