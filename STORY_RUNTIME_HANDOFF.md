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

## Main integration follow-up (2026-12-01)

### Confirmed interaction failure

- `PF_System_GameRoot` serialized `PlayerInteractor2D.interactionLayers` as `Nothing` (`m_Bits: 0`).
- `PlayerInteractor2D` therefore called `Physics2D.OverlapCircleAll` with an empty mask and never obtained a target. The call chain stopped before Stage/Flag checks and before `DialogueWorldInteractable2D.Interact`, so manually assigning DialogueUI could not fix it.
- All eight StoryRooms prefabs use Default layer and their investigation/direct-pickup/inspection-pickup source prefabs contain enabled Trigger colliders.
- Runtime fallback now treats a zero mask as Default and resolves missing DialogueUI/InventoryUI references. Target distance now uses the hit collider's closest point rather than the story object's pivot.
- Existing `INT_LivingRoom_Photo` and new `INT_WallPhoto` can still compete if their colliders overlap exactly. This is not the global failure cause; it remains a focused Play Mode check after detection is restored.

### Source changes added in this follow-up

- `PlayerInteractor2D`: zero LayerMask fallback, UI auto-resolution, collider-based nearest target.
- `StoryMusicInputController`: after `homework_2015_attempted`, L writes `music_2015_started` once during `HomePast2015`; dialogue/inventory input blocks it.
- `StoryEventPlaybackBridge`: presentation contract with `PlayEvent(string eventId)`, `OnEventRequested`, `OnEventCompleted`, and `ReportEventCompleted(string eventId)`.
- `StoryAutoDialogueTrigger`: optional presentation event before dialogue, completion wait, safe direct-dialogue fallback when A has not subscribed, and existing one-attempt-per-condition-change protection.
- StoryImporter: import/export support for `autoPresentationEventId`.
- `StoryRuntimePrefabConfigurator`: prepared GameRoot setup, formal travel answers/item references, stage validation data, explicit automatic triggers, and the `father_enter_2015` presentation event. It remains unexecuted.

### Formal travel configuration prepared

- Old/mother photo (`CFG_Item_OldPhoto`, GUID `69930a25fa4a6ec4c99df7675b244b9f`) -> 2015-09-07; required current items: key, diary, photo.
- Bookmark (`CFG_Item_Bookmark`, GUID `90720f1760d6e9047b9872f140690514`) -> 2016-12-31; required current items: manga book and bookmark.
- Pink bear (`CFG_Item_PinkBear`, GUID `618c89e08046e05479d96e0a3ad299e4`) -> 2014-04-05; required current items: folder, old newspaper, pink bear.
- The first photo completion flag is the actual configured `old_photo_collected` (not a guessed display-name flag).

### Verification status after follow-up

- Source complete: yes.
- Static diff check for owned source/tool files: passed.
- StoryRooms object preservation: 79 Object IDs, 79 unique, unchanged before prefab configuration.
- Unity compilation: not confirmed. Batch Mode was blocked by the project's active `UnityLockfile` and exited before loading the project.
- Prefab configuration: not executed.
- Play Mode investigation/pickup tests: not executed.
- Formal scene `SCN_L01_LivingRoom` remains user-modified and was not edited by this work.

### Unity compile and prefab application result

- Unity 2022.3.62f3c1 Batch Mode completed with exit code 0.
- No C# compiler error or compilation failure was reported.
- `StoryRuntimePrefabConfigurator.Apply` completed successfully and reported that it did not modify formal map scenes.
- GameRoot interaction mask is now explicitly Default (`m_Bits: 1`) in addition to the runtime zero-mask fallback.
- GameRoot contains `StoryMusicInputController` and `StoryEventPlaybackBridge`.
- Initial inventory remains empty; the old-photo ItemData asset remains available for story pickup.
- All eight StoryRooms still contain 79 Object IDs and all 79 are unique.
- The 2015 chain now has permanent completion guards:
  - father at door -> `father_2015_left_room`
  - resume homework -> `homework_2015_resumed`
  - replay music -> `music_2015_replay_completed`
- The second choices on father-at-door and resume-homework close without executing the outer completion callback. Choosing them therefore does not advance the chain.
- Father entry requests presentation event `father_enter_2015`; if A has not subscribed, the runtime logs a warning and safely continues the dialogue instead of deadlocking.
- Formal travel dates, relic references, and required current-item configurations were written to GameRoot using the verified ItemData assets.
- Prefab configuration is complete. Play Mode investigation/pickup/chain verification remains pending and must not be reported as passed.

## Performance interface handoff

- `StoryEventPlaybackBridge` is mounted on `PF_System_GameRoot` and persists with the existing GameRoot lifecycle.
- A must register each supported ID with `RegisterHandler` and unregister the same delegate in `OnDisable`. A generic `OnEventRequested` observer does not claim support for an ID.
- `PlayEvent(string)` refuses unknown IDs and concurrent duplicate requests. `ReportEventCompleted(string)` accepts only the currently playing ID and fires `OnEventCompleted` once.
- A 60-second unscaled timeout logs an error and safely completes the event if a registered handler never reports completion.
- While `IsPlaying` is true, player movement, world interaction, backpack/calendar input, and the story L-key action are blocked.
- Configured IDs:
  - `father_enter_2015`: after `music_2015_intro_completed`, before the father-at-door dialogue.
  - `father_leave_playerroom_2015`: after the final line of the affirmative father-at-door choice; `father_2015_left_room` is written only after completion.
  - `father_leave_clothes_2015`: after “那我就扔了。” and before the plastic-bag narration; `father_clothes_2015_completed` is written only after the remaining narration completes.
- `GameAudioController` now exposes `PlayBackgroundMusic`, `StopBackgroundMusic`, `PauseBackgroundMusic`, and `ResumeBackgroundMusic`. The L-key story action calls `PlayBackgroundMusic` before writing `music_2015_started`.
- Unity 2022.3.62f3c1 Batch Mode compiled and applied this configuration with exit code 0 and no C# compiler errors. Play Mode animation timing remains unverified.
