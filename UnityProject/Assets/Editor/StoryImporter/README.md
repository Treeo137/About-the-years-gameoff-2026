# Story Importer

Open the editor tool from `Tools > Story Importer`.

## Safe workflow

1. Commit or stash unrelated work.
2. Close or save scenes that have unsaved changes.
3. Select a UTF-8 JSON file.
4. Select the import scope.
5. Run **Preview / Validate**.
6. Resolve every `[Error]`. Warnings require human review.
7. Run **Execute Import**.
8. Review the Unity Console, affected scenes, ItemData assets, and Git diff.

Preview opens unloaded scenes additively for inspection and closes them without
saving. It does not write scene or asset files. Import validates the complete
batch again before creating assets or saving scenes.

## Matching rules

Each scene record requires an exact Unity scene asset path. An interaction is
matched in this order:

1. Existing `WorldInteractable2D.ObjectId`, when supplied.
2. Exact full hierarchy path, when supplied.
3. Required component type.

When Object ID and hierarchy path point to different objects, or either match
is ambiguous, that record is blocked. Object names alone are never searched
across the project. Supported component type strings are `Interactable2D`,
`StoryPickup2D`, and `DialogueWorldInteractable2D`.

The first import of a new StoryPickup may use an exact hierarchy path plus the
desired Object ID. The importer then writes that ID to the existing
`StoryPickup2D`; it never creates the map object or component.

## Missing, empty and null values

- Missing reference, string, or array field: preserve the current value.
- String explicitly set to `""`: clear the string.
- Array explicitly set to `[]`: clear the array.
- Item icon field omitted or `null`: preserve the current icon because Unity
  `JsonUtility` cannot distinguish these cases.
- A supplied `dialogueEntries` array replaces the entire line array. Within
  that replacement, a missing or null portrait means that line has no portrait;
  missing speaker/text become empty strings.
- Value types use explicit `set...` switches. For example,
  `setTargetYear: true` applies `targetYear`; when false or omitted the current
  value is preserved.

Imports replace supplied dialogue arrays; they never append, so importing the
same JSON repeatedly does not duplicate dialogue or choices.

## ItemData fields

Supported fields:

- `itemId` (required and unique)
- `assetPath` (optional for new assets; defaults to
  `Assets/Items/CFG_Item_<itemId>.asset`)
- `displayName`
- `description`
- `category` (`Item` or `Relic`, retained because it exists in runtime data)
- `icon` (`assetPath` plus optional/required `spriteName`)
- `isCalendarRelic`, `targetYear`, `targetMonth`, `targetDay` using explicit
  `set...` switches

Existing ItemData is found by `itemId` across the project and updated in place,
preserving its GUID and references. Duplicate existing IDs block import.

## Dialogue fields

`dialogueEntries` maps to the current `DialogueLine[]`:

- `speakerName`
- `text`
- `portrait`

`dialogueChoices` maps to the existing `DialogueChoice[]`:

- `text`
- `followUpLines`

The importer writes only the new per-line fields and does not duplicate data in
legacy `dialogueLines`. Runtime paginated choice behavior is unchanged.

## Sprite references

Only explicit Unity asset paths are accepted. The importer does not change
texture Import Settings.

```json
"portrait": {
  "assetPath": "Assets/Art/Characters/Protraits/Father.png",
  "spriteName": "Father_Angry"
}
```

If an asset contains exactly one Sprite, `spriteName` may be omitted. Sprite
sheets with multiple Sprites require an exact sub-Sprite name. Missing or
ambiguous matches are blocking errors.

## StoryPickup2D fields

Supported fields:

- inherited `objectId`
- `item` through `itemId`
- `pickupMode`: `Direct` or `AfterInspectionDialogue`
- `inspectionDialogue`: automatically bound to the `Interactable2D` on the
  same GameObject when the inspection mode is supplied
- `directPrompt`
- `inspectionPrompt`
- `visibleStages`
- `visibilityRequiredFlag`
- `pickupStages`
- `pickupRequiredFlag`
- `completedFlag`

Runtime-only and scene-specific references such as InventoryModel, DialogueUI,
and visibilityRoot are deliberately preserved.

## Export

Enter one exact scene asset path and select **Export Scene JSON**. Export covers
Interactable2D dialogue entries, choices, StoryPickup2D, and ItemData referenced
by exported pickups. The JSON is suitable for review and re-import.

## Undo and recovery

- Existing objects and ItemData updates use `Undo.RecordObject`.
- New ItemData uses `Undo.RegisterCreatedObjectUndo`.
- Scene objects are never created.
- Scene saves and asset creation are disk operations. Unity Undo support can
  vary after save/reload; use Git to restore saved scene/asset files reliably.
- If import reports an exception, stop, inspect Git diff, use Unity Undo while
  the session is open, or restore affected files from Git.

## Not implemented in P0

- TaskManager task rule import.
- GameFlowController CalendarTravelRule import.
- TravelValidationCoordinator stage configuration import.
- Automatic discovery of dynamically generated Flags.
- Creating scene objects, components, colliders, NPCs, exits, or spawn points.
- Filename-only Sprite matching.

Current task structures were inspected. They can be added later without
changing runtime code, but are intentionally deferred so P0 dialogue, choices,
items, and pickups remain the stable delivery.
