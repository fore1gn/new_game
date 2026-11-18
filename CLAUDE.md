# new_game

Unity 6 (6000.3.6f1) project using URP 17.3. Input is handled by both the new Input System (`InputSystem_Actions.inputactions`) and the legacy `Input` class (Active Input Handling = Both).

## Direction: story-driven RPG

The game is being restructured into a **small, story-driven RPG**. The current code comes from an earlier class-based movement shooter and is being reworked.

- Design new features for an RPG: one protagonist, story/quest flow, dialogue, progression, and scene/state management.
- Don't extend the old multi-class/arena systems (5 weapon classes, C4/Wall perks). Treat them as legacy that may be cut or reworked.
- Don't restructure or delete systems unless asked. If a request pulls against this direction, say so.

## Current state

- **Scenes** (build order): `MainMenu` → `SampleScene` (gameplay). `mainMenu.PlayGame()` loads the next build index.
- **Player:** there is no player in `SampleScene`. `PlayerSpawner` (`Assets/Scripts/PlayerSpawn.cs`) spawns its `defaultCharacter` (currently `RocketCharacter`) on Start at `spawnPoint`. The class select and perk menus were removed.
- **Movement** uses Kinematic Character Controller (KCC). `Player` (`Assets/Scripts/Player/Player.cs`) implements `ICharacterController`; `PlayerCamera` handles look.
- **Weapons/classes:** `Assets/Scripts/Classes/`, with prefabs in `Assets/Prefabs/*Character.prefab`. **Perks:** `Assets/Scripts/Player/Perks/`. **UI:** `Assets/Scripts/UI/` (`PauseMenu`, `PlayerUI`).

## Gotchas

- **KCC:** assign `motor.CharacterController = this` in `Awake()`, not `Start()`. The motor registers with `KinematicCharacterSystem` on instantiate, and the system can tick before `Start()`, which causes a NullReferenceException in `KinematicCharacterMotor.UpdatePhase1`.
- **Pause gating:** gameplay scripts early-return on `PauseMenu.isMenuOpen`. New input-driven scripts should do the same, or move to a shared game-state check.
- **Vendor code:** don't modify third-party packs: `KinematicCharacterController/`, `EffectCore/`, `JC_StylizedRocks_Lite/`, `Low Poly * Weapon Pack */`, `Thirdparty/`, `TextMesh Pro/`.
- **Line endings:** `.gitattributes` keeps Unity YAML (`.unity`, `.prefab`, `.meta`, `.asset`) as LF. `.cs` files are CRLF in the working copy. Git Bash `sed -i` strips CRs, so use the Edit tool or restore CRLF afterwards.
- **Editing scenes/prefabs as text:** remove whole objects (including their components, child transforms and stripped prefab-instance docs), then check that no `{fileID: X}` references are left dangling. If Unity has the scene open, the user must reload it instead of saving over it.
- **Compile check without Unity:** `dotnet build Assembly-CSharp.csproj`. Unity regenerates the `.csproj` files, so they can list deleted files until Unity has refreshed.
