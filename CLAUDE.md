# new_game

Unity 6 (6000.3.6f1) project using URP 17.3. Input is handled by both the new Input System (`InputSystem_Actions.inputactions`) and the legacy `Input` class (Active Input Handling = Both).

## Direction: story-driven RPG

The game is being restructured into a **small, story-driven RPG**. The current code comes from an earlier class-based movement shooter and is being reworked.

- Design new features for an RPG: one protagonist, story/quest flow, dialogue, progression, and scene/state management.
- Don't extend the old multi-class/arena systems (5 weapon classes, C4/Wall perks). Treat them as legacy that may be cut or reworked.
- Don't restructure or delete systems unless asked. If a request pulls against this direction, say so.

## Current state

- **Scenes** (build order): `MainMenu` → `SampleScene` (gameplay). `mainMenu.PlayGame()` loads the next build index.
- **Player:** there is no player in `SampleScene`. `PlayerSpawner` (`Assets/Scripts/PlayerSpawn.cs`) spawns its `defaultCharacter` (currently `PlayerCharacter`) on Start at `spawnPoint`. The class select and perk menus were removed.
- **Movement** uses Kinematic Character Controller (KCC). `Player` (`Assets/Scripts/Player/Player.cs`) implements `ICharacterController`; `PlayerCamera` handles look.
- **Weapons/classes:** `Assets/Scripts/Classes/`, with prefabs in `Assets/Prefabs/*Character.prefab`. **Perks:** `Assets/Scripts/Player/Perks/`. **UI:** `Assets/Scripts/UI/` (`PauseMenu`, `PlayerUI`).
- **Dialogue** uses ink (`com.inkle.ink-unity-integration` 2.x: `.ink` files import as `InkFile` assets, no `.json`). `DialogueManager` (`Assets/Scripts/Dialogue/`) runs one main story (`Assets/Dialogue/Main.ink`, which INCLUDEs a file per character); each conversation is a knot, and `#speaker: Name` tags name the speaker. The user builds the dialogue box UI in the editor; the code only fills in the slots it's given.
- **Story → world:** dialogue changes the world through ink variables. A component watches a variable with `Story.ObserveVariable`; for example `StoryGate` (`Assets/Scripts/StoryGate.cs`) rises when `gates_open` (set in `Guard.ink`) becomes true.
- **Items/inventory:** each item is an `ItemData` asset (`Assets/Items/`, Create > Game > Item). `ItemPickup` (an `IInteractable`) adds it to `Inventory` (on the player prefab, `Inventory.Instance`). `InventoryMenu` (scene UI, toggled by the `Inventory` input action, I) fills a window the user builds, one `InventorySlot` per item.
- **Interaction:** `PlayerInteractor` (on the player) raycasts from `Camera.main` for an `IInteractable` (for example `DialogueNPC`) and shows `InteractionPrompt`. `Door`, `ElevatorLever` and `ZipLine` still handle Interact themselves and show no prompt.

## Gotchas

- **KCC:** assign `motor.CharacterController = this` in `Awake()`, not `Start()`. The motor registers with `KinematicCharacterSystem` on instantiate, and the system can tick before `Start()`, which causes a NullReferenceException in `KinematicCharacterMotor.UpdatePhase1`.
- **Pause gating:** pausing sets `Time.timeScale = 0` and `AudioListener.pause = true`, so anything on scaled time stops by itself. Don't use unscaled time or `ignoreListenerPause` for gameplay. `Update` still runs while paused, so scripts that read gameplay input must early-return on `GameState.InputBlocked` (true while the pause menu, a conversation or the inventory is open). Conversations and the inventory don't stop time, so scripts that only need to stop while paused (enemies) check `PauseMenu.isMenuOpen` instead.
- **Post-processed UI:** `PostProcessedCanvas` makes a canvas Screen Space - Camera on `Camera_Viewmodel` (the last camera in the player's stack) at runtime, so bloom and the rest of the volume reach the UI. That camera's Culling Mask includes the UI layer, so a world-space canvas on the UI layer would draw over everything; put world-space UI on another layer. Overlay canvases still draw on top of post-processed ones, whatever their Sort Order.
- **Vendor code:** don't modify third-party packs: `KinematicCharacterController/`, `EffectCore/`, `JC_StylizedRocks_Lite/`, `Low Poly * Weapon Pack */`, `Thirdparty/`, `TextMesh Pro/`.
- **Line endings:** `.gitattributes` keeps Unity YAML (`.unity`, `.prefab`, `.meta`, `.asset`) as LF. `.cs` files are CRLF in the working copy. Git Bash `sed -i` strips CRs, so use the Edit tool or restore CRLF afterwards.
- **Editing scenes/prefabs as text:** remove whole objects (including their components, child transforms and stripped prefab-instance docs), then check that no `{fileID: X}` references are left dangling. If Unity has the scene open, the user must reload it instead of saving over it.
- **Compile check without Unity:** `dotnet build Assembly-CSharp.csproj`. Unity regenerates the `.csproj` files, so they can list deleted files until Unity has refreshed.
