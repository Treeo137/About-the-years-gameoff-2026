# Story Runtime Handoff

## Scope boundary

- Runtime code, StoryImporter, StoryRooms prefab data, and isolated validation tools are maintained here.
- Formal map scenes, object placement, collider geometry, and furniture mapping remain user-owned and are not modified by this batch.
- Unity Batch Mode and prefab writes are deferred until the user saves and closes Unity.

## Module status

### A. Conditional interactions — implemented, pending Unity compile/runtime verification

- `DialogueWorldInteractable2D` supports an optional Forbidden Flag.
- `StoryPickup2D` supports separate visibility and pickup Forbidden Flags.
- Empty fields preserve the old behavior.
- `CanInteract` and pickup visibility are evaluated from the current `GameFlowController` state, so repeated interaction scans see updated flags without duplicated state.
- The idempotent `StoryRuntimePrefabConfigurator` contains explicit Object ID mappings for the wardrobe, drawer, 2015 desk/homework states, and old-newspaper book states. It never searches by display text and never edits formal map scenes.

### B. Choice results — implemented, pending Unity compile/runtime verification

- `DialogueChoice.completion` defaults to `CompleteInteraction`, preserving existing serialized choices.
- `CloseWithoutCompletion` closes normally but does not invoke the outer interaction completion callback. This prevents “No” from picking up an item or completing the outer interaction.
- `DialogueChoice.resultFlag` is written only after all follow-up lines finish.
- Escape cancellation writes no result flag and invokes no completion callback.
- Choice result configuration is keyed by Object ID and option index, never localized display text.

### C. Automatic narrative chaining — implemented, pending Unity compile/runtime verification

- `StoryAutoDialogueTrigger` supports `ManualOnly`, `OnSceneEntered`, and `WhenConditionsMet`.
- Stage/Required/Forbidden conditions remain owned by `DialogueWorldInteractable2D`.
- Completed events are guarded by a configurable flag (falling back to the interaction Completed Flag).
- Automatic attempts are armed by scene/world/flag changes and do not reopen every frame after completion or cancellation.
- Dialogue completion sets its flag synchronously after closing; a dependent trigger can open in the same call chain, avoiding a free-movement frame between chained events.
- Automatic triggers are attached only for an explicit Object ID allowlist; `EVT_` names alone never cause execution.

### D. 2014 special disappearing choices — deferred

Data is preserved. No text-based special-case behavior was added.

### E. Initial inventory — implemented, pending Unity verification

- Removed the test old-photo reference from `PF_System_GameRoot` initial `items` only.
- `CFG_Item_OldPhoto` remains intact and can still be acquired by formal story pickup.
- Inventory capacity and existing save data are unchanged.

### F. Backpack rereading/detail image — deferred

No ItemData or InventoryUI changes were made in this batch.

### G. Input isolation — statically checked, runtime verification pending

- Existing movement and interaction scripts already block while `DialogueUI.IsOpen`.
- Choice resolution remains deferred to `LateUpdate`, preventing the selection Enter key from immediately advancing the first follow-up line.
- Automatic chaining uses the existing DialogueUI lock and does not add a second input manager.

## StoryImporter fields

Interaction:

- `forbiddenFlag`
- `autoTriggerMode`
- `autoCompletionGuardFlag`

Choice:

- `completion`
- `resultFlag`

Pickup:

- `visibilityForbiddenFlag`
- `pickupForbiddenFlag`

Validation, application, and export support were added for every field. Existing JSON without these fields retains existing behavior.

## Inspector/runtime APIs

- `StoryAutoDialogueTrigger.TryTrigger()` provides the manual/external trigger entry point.
- `DialogueWorldInteractable2D.RequiredFlag`, `ForbiddenFlag`, `CompletedFlag`, and `DialogueUI` are read-only runtime accessors.
- `DialogueChoiceCompletion.CompleteInteraction` is the backward-compatible default.
- `DialogueChoiceCompletion.CloseWithoutCompletion` is intended for negative/cancel-style choices that still close cleanly.

## Prefab configuration status

- The configuration tool is prepared but has not yet been executed while Unity is open for user map assembly.
- After the user saves and closes Unity, run exactly one compile/configuration pass via `StoryRuntimePrefabConfigurator.Apply`, then inspect all eight StoryRooms prefabs.
- The tool is idempotent and refuses Play Mode.
- No formal map scene is a target.

## Pending formal data

- Travel answers and exploration rules remain to be entered after this runtime batch. Confirmed design values are documented separately; this batch does not silently replace current test CalendarTravelRule data.
- Some choice-bearing Object IDs may not yet contain two choices. The configurator reports these and leaves them unchanged instead of guessing.
- Formal automatic-event prerequisites must be checked during the prefab pass; events with missing Required/Completed Flags must not be enabled blindly.

## Verification state

- Static diff check: passed, except existing line-ending warnings on the production report and workspace scene.
- Unity compilation: not yet run because Unity is currently being used for formal map assembly.
- Play Mode tests: not run.
- Formal map scenes: not modified by this runtime batch.

## Next safe checkpoint

1. User saves and closes Unity.
2. Run one Unity batch compile and prefab configuration pass.
3. Confirm zero compiler errors.
4. Confirm eight StoryRooms prefabs and all existing Object IDs remain present.
5. Verify configured flags/choice results/auto-trigger components and update this report with actual results.
