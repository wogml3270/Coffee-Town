# Unity Project Context

<!-- unity-onboarding:generated:start -->

## Project Summary

- Project root: `/Users/jaeheepark/work/side-project/coffee-town`
- Current product: Coffee Town `0.3.0-alpha`, with a legacy React prototype retained under `legacy-web/`.
- Last analyzed: 2026-08-23
- Last analyzed commit: `2ebbba3`

## Confirmed Environment

- Unity version: `6000.3.22f1` (`1c726e1fb402`)
- Render pipeline: the URP `17.3.0` package remains installed, but no Scriptable Render Pipeline asset is assigned; the active 2.5D uGUI prototype uses the built-in pipeline.
- Input system: Both (`activeInputHandler: 2`); Input System package `1.20.0` is installed.
- Target platforms: Android and iOS settings exist; the repository's documented/automated build path is currently macOS.

## Important Packages And Frameworks

| Area | Finding | Confidence | Evidence |
| --- | --- | --- | --- |
| Rendering | URP `17.3.0` package installed; no pipeline asset assigned for the active 2.5D prototype | Confirmed | `Packages/manifest.json`, `ProjectSettings/GraphicsSettings.asset`, `ProjectSettings/QualitySettings.asset` |
| Input | Input System `1.20.0`; project accepts both legacy and new input backends | Confirmed | `Packages/manifest.json`, `ProjectSettings/ProjectSettings.asset` |
| UI | uGUI `2.0.0` with runtime-created Canvas/UI | Confirmed | `Packages/manifest.json`, `Assets/CoffeeTown/Runtime/FrontEndFlow.cs` |
| Testing | Unity Test Framework `1.6.0` with EditMode tests | Confirmed | `Packages/manifest.json`, `Assets/CoffeeTown/Tests/EditMode/` |
| External services | Supabase source remains in the repository but is not instantiated by the active local-only flow | Confirmed | `Assets/CoffeeTown/Runtime/SupabaseAuthService.cs`, `Assets/CoffeeTown/Runtime/FrontEndFlow.cs` |
| Unity MCP | CoplayDev Unity MCP Git package is installed and the connected Editor responds | Confirmed | `Packages/manifest.json`, read-only Editor command on 2026-08-23 |

## Directory Structure

| Path | Purpose | Confidence | Evidence |
| --- | --- | --- | --- |
| `Assets/CoffeeTown/Core` | Engine-independent manufacturing, progression, fever, and upgrade rules | Confirmed | `CoffeeTown.Core.asmdef`, representative source files |
| `Assets/CoffeeTown/Runtime` | MonoBehaviours, UI, scene flow, stations, audio, and service integration | Confirmed | `CoffeeTown.Runtime.asmdef`, representative source files |
| `Assets/CoffeeTown/Editor` | Project generation, audio generation, and build tooling | Confirmed | `CoffeeTown.Editor.asmdef`, `ProjectBuilder.cs` |
| `Assets/CoffeeTown/Tests/EditMode` | NUnit EditMode coverage for deterministic rules and selected runtime helpers | Confirmed | `CoffeeTown.Tests.EditMode.asmdef`, `ManufacturingRulesTests.cs` |
| `Assets/CoffeeTown/Scenes` | Unity scenes | Confirmed | `BaristaPrototype.unity` |
| `Assets/CoffeeTown/Resources` | Runtime-loaded art and audio | Confirmed | directory contents |
| `legacy-web` | Preserved React/Vite prototype; not the primary Unity runtime | Confirmed | `README.md`, directory contents |

## Assembly Boundaries

| Assembly | Responsibility | Key references | Notes |
| --- | --- | --- | --- |
| `CoffeeTown.Core` | Deterministic game rules | None; `noEngineReferences: true` | Plain C# domain layer |
| `CoffeeTown.Runtime` | Unity runtime integration | `CoffeeTown.Core`, `Unity.ugui` | MonoBehaviours and presentation |
| `CoffeeTown.Editor` | Editor/build tools | `CoffeeTown.Runtime` | Editor only |
| `CoffeeTown.Tests.EditMode` | EditMode tests | `CoffeeTown.Core`, `CoffeeTown.Runtime` | Editor only, not auto-referenced |

## Scenes And Startup Flow

- Enabled build scene: `Assets/CoffeeTown/Scenes/BaristaPrototype.unity`.
- Startup scene: `BaristaPrototype`.
- Title, hub, stage select, shop, profile, settings, and shift UI are composed inside the single scene by `FrontEndFlow` and `CafePrototypeBootstrap`.

## Architecture

| Pattern | Finding | Confidence | Evidence |
| --- | --- | --- | --- |
| Domain/runtime split | Plain C# rules are separated from Unity-facing runtime code by asmdefs | Confirmed | Core and Runtime asmdefs/source |
| Presentation | MonoBehaviour-driven runtime with explicit `Configure` calls and events | Confirmed | `ShiftController.cs`, `FrontEndFlow.cs`, view classes |
| Timing | Coroutines for station work; one central Update for shift clock/fever/automation | Confirmed | `ShiftController.cs` |
| Persistence | PlayerPrefs-only runtime persistence for progress, upgrades, audio, and character selection | Confirmed | `ShiftController.cs`, `FrontEndFlow.cs`, `GameAudio.cs`, `BaristaCharacterCatalog.cs` |
| Scene composition | Editor script generates the prototype scene and code-created UI | Confirmed | `ProjectBuilder.cs`, `CafePrototypeBootstrap.cs`, `FrontEndFlow.cs` |

## Coding Conventions

- Namespace style: file-scoped responsibility under brace-style `CoffeeTown.Core`, `CoffeeTown.Runtime`, `CoffeeTown.Editor`, and `CoffeeTown.Tests` namespaces.
- Serialized fields: existing prototype favors runtime `Configure` methods and private fields; new Inspector-authored components should use `[SerializeField] private`.
- Async: coroutines for runtime timing and UnityWebRequest; no general Task/UniTask framework.
- Comments/docs: concise code with few XML docs; intent-focused comments are appropriate for lifecycle or integration constraints.

## Testing And Validation

- EditMode tests: Present under `Assets/CoffeeTown/Tests/EditMode`.
- PlayMode tests: None found.
- CI/build validation: No Unity CI workflow found. `ProjectBuilder.cs` contains a macOS build path, and the README records a prior macOS development build.

## Available Unity Tooling

| Capability | Status | Evidence |
| --- | --- | --- |
| `unity.connection.status` | available | Read-only Editor command succeeded against this project |
| `unity.editor.version` | available | Editor returned `6000.3.22f1` |
| `unity.console.read` | available | Console baseline read on 2026-08-23 |
| `unity.scene.list` | available through read-only Editor command | Active/build scene inspection succeeded |
| `unity.scene.inspect` | limited | Serialized scene file and Editor APIs available; no dedicated hierarchy inspection used |
| `unity.buildsettings.read` | available through read-only Editor command | Enabled build scene returned |
| `unity.gameobject.inspect` | unverified | No dedicated capability used |
| `unity.asset.search` | available through repository/Editor APIs | Repository inspection confirmed |
| `unity.package.read` | available through repository files | Manifest and lock file inspected |
| `unity.tests.list` | available through Editor APIs | Not invoked during onboarding |
| `unity.tests.run` | available through Editor APIs | Not invoked during onboarding |
| `unity.playmode.read` | available | Editor reported `IsPlaying=False` |
| `unity.profiler.read` | unverified | No profiler capability inspected |

## Important Constraints

- The worktree already contains many modified and untracked user-owned files. Avoid unrelated rewrites and scene/prefab saves.
- The active gameplay is a screen-space 2.5D café: equipment is tapped, ingredients are dragged between inventory and stations, and character actions are presentation-driven.
- Character selection and progression are stored locally with `PlayerPrefs`; dormant Supabase source remains for preservation but is not added to the scene.
- Character sheets keep their requested black-background source and use the `CoffeeTown/UI/BlackKey` material only for in-café compositing.
- Floor contamination and espresso-machine overheat are adapted to the 2.5D interaction loop: tap to clean and repeated tap to repair.

## Unknowns And Confidence

- Final production balancing for contamination frequency, slowdown, and overheat cadence remains open to playtest tuning.
- There are currently no PlayMode tests; visual and interaction regressions require Editor Play Mode validation in addition to EditMode rules tests.

## Source Files Inspected

- `README.md`
- `ProjectSettings/ProjectVersion.txt`
- `ProjectSettings/EditorBuildSettings.asset`
- `ProjectSettings/GraphicsSettings.asset`
- `ProjectSettings/QualitySettings.asset`
- `ProjectSettings/ProjectSettings.asset`
- `Packages/manifest.json`
- `Packages/packages-lock.json`
- all first-party `.asmdef` files
- representative Core, Runtime, Editor, test, and scene files under `Assets/CoffeeTown`

<!-- unity-onboarding:generated:end -->
