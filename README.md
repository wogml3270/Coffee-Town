# Coffee Town

Coffee Town is a 2D pixel-art barista simulation built with Unity 6.3 LTS.

The previous React prototype is preserved in `legacy-web/`. It is reference material only; the Unity project at the repository root is the production game.

## Open the project

1. Open Unity Hub.
2. Choose **Add > Add project from disk**.
3. Select this repository directory.
4. Open it with Unity `6000.3.22f1`.
5. Open `Assets/CoffeeTown/Scenes/BaristaPrototype.unity` and press Play.

## Architecture

- `Core`: engine-independent immutable state and pure manufacturing rules.
- `Runtime`: Unity views, input, animation, and orchestration.
- `Editor`: repeatable scene generation and project setup.
- `Tests`: EditMode tests for the manufacturing rules.

Unity-facing code uses small `MonoBehaviour` classes. Game rules stay deterministic and testable without the Unity runtime.

## First vertical slice

Drag the movable work item through these fixed stations:

`Beans -> Grinder -> Portafilter -> Tamper -> Espresso Machine -> Cup Shelf -> Hot Water -> Serve`

Stations take real processing time. Input remains locked until the station progress reaches 100%.
