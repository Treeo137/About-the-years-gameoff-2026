# Inventory UI Selective Port

This editor-only tool ports the reusable parts of the A-version inventory UI
without replacing a scene file.

Open the target scene, then choose **Tools > About the Years > Inventory UI
Selective Port**. Run **检查当前场景** first. **应用安全移植** is enabled through
the normal button only after the user has reviewed that report.

The operation is idempotent, uses Unity Undo, and is disabled while entering or
running Play Mode. It creates or reuses:

- `SettingsRoot` and four setting text objects;
- one optional `SlotIcon` child under each of the eight existing slot texts;
- the separate bottom `InfoPanel`, reusing `dialogue_panel.PNG`;
- one `GameSettingsController` on the existing game-flow host if missing.

It binds only `settingsController`, `settingsRoot`, `settingTexts`, and
`slotIcons`. It refuses to run when the existing InventoryModel, DialogueUI,
TravelValidationCoordinator, InventoryPanel, SlotsRoot, or eight slot texts are
not already bound.

It also applies the RectTransform, anchor, pivot, font, font size, alignment,
and color values read from A commit `e9072f3` for the panel, tabs, eight item
slots, calendar controls, settings controls, and description panel. Tab labels
are normalized to `物品 / 年历 / 设置`. Slot icons and the calendar icon keep
their aspect ratio. The tool can optionally assign
`Assets/Art/UI/Backpack 1.PNG` to the existing InventoryPanel Image. It never
deletes or replaces the existing `backpack.PNG`.

The scene is marked dirty but is not saved automatically. Review the Hierarchy,
Inspector, dialogue choices, old-photo pickup, and travel-validation references
before saving.
