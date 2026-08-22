<p align="right"><a href="README.md">한국어</a> · <strong>English</strong></p>

# Coffee Town

Coffee Town is a mouse-driven 2.5D pixel-art cafe production game built with Unity 6.3 LTS. Players prepare ingredients from fixed cafe equipment, drag them through valid drink recipes, serve timed orders, and reinvest earnings into the cafe.

The earlier React prototype remains under `legacy-web/` as reference material. The Unity project at the repository root is the production game.

## Current version

`0.3.0-alpha` — Stage progression and cafe workshop update (2026-08-22)

## Open and run

1. Open Unity Hub.
2. Choose **Add > Add project from disk** and select this repository.
3. Open with Unity `6000.3.22f1`.
4. Open `Assets/CoffeeTown/Scenes/BaristaPrototype.unity`.
5. Press Play.

## Legacy web development and deployment

The React/Vite web version is preserved independently under `legacy-web/`. Root npm commands delegate to that project, so the existing workflow remains available.

```bash
npm run web:install
npm run dev
npm run test
npm run build
```

The root `vercel.json` instructs Vercel to install dependencies in `legacy-web` and deploy `legacy-web/dist`. The Vercel project's Root Directory can therefore remain at the repository root.

## How to play

- Click a generator such as the grinder, cup shelf, milk fridge, ice maker, water dispenser, or syrup container.
- Wait for production to reach 100%. The generator then enters a separate reuse cooldown.
- Drag an inventory item onto compatible equipment to process it.
- Drag one inventory slot onto another to combine ingredients.
- Drag the completed drink onto the pickup bell to serve it.
- Leaving an active shift discards gold and XP earned during that shift.

Stage 1 repeats only hot Americano and cafe latte orders. Later stages unlock one menu and its required equipment at a time:

1. Hot Americano and cafe latte
2. Iced Americano, ice maker, cold cups, and cold water
3. Lemonade, lemon syrup, and sparkling water
4. Iced cafe latte
5. Grapefruit ade and grapefruit syrup

Lemonade and grapefruit ade require sparkling water; milk is rejected by the recipe rules.

## Progression and workshop

- Five cafe stages unlock by cafe level.
- Successful shifts award gold, XP, and a one-to-three-star time rating.
- Grinder, espresso machine, and steam-wand upgrades reduce real processing time.
- Inventory starts with four usable slots and expands to six through workshop upgrades.
- Grinder automation unlocks at Cafe Level 5 and can be upgraded three times.
- Purchased upgrades persist locally and sync to Supabase `user_upgrades` for signed-in players.

The workshop is available only outside an active shift.

## Authentication and cloud progress

Kakao and Google OAuth are handled by Supabase Auth.

- Unity Editor callback: `http://127.0.0.1:54321/auth/callback`
- Native build callback: `coffeetown://auth/callback`
- Web callback: `<origin>/auth/callback`

Successful login loads the provider display name and profile image, merges guest gold/XP/level with `user_progress`, and loads cloud upgrades. See `SUPABASE_SETUP.md` for provider and redirect configuration.

## Audio and settings

Coffee Town includes generated cafe BGM and interaction sound effects. The settings screen provides independent BGM and effect volume sliders and mute controls. Values persist through `PlayerPrefs`.

## Architecture

- `Assets/CoffeeTown/Core`: deterministic manufacturing, recipes, and stage progression.
- `Assets/CoffeeTown/Runtime`: UI, inventory drag-and-drop, station timing, audio, authentication, and orchestration.
- `Assets/CoffeeTown/Editor`: repeatable project setup, audio generation, macOS build, and OAuth URL-scheme registration.
- `Assets/CoffeeTown/Tests`: EditMode coverage for recipe rules, timing upgrades, and stage unlocks.
- `supabase`: RLS-enabled schema, catalog seed data, user progress, upgrades, sessions, and Realtime publication configuration.

## Validation for 0.3.0-alpha

- Unity runtime compilation passed with no Coffee Town C# errors.
- Core assertions passed for staged equipment unlocks, iced Americano, and sparkling-water lemonade.
- Automated Stage 5 playthrough completed seven orders across all six unlocked menu types.
- Inventory consumption, invalid combination rejection, generator cooldown blocking, processing completion, and serving were exercised in Play Mode.
- Active scene audit reported zero missing MonoBehaviour references.
- macOS development player built at `/private/tmp/CoffeeTownBuild/Coffee Town.app`.
- The built app contains the `coffeetown` URL scheme in `Info.plist`.

The macOS build emits shader warnings from Unity's installed Sentis/AI packages; these are package warnings and did not fail the player build.

## Version history

### 0.3.0-alpha — 2026-08-22

- Added real Stage 2–5 menu and equipment progression.
- Added iced Americano, iced cafe latte, lemon ade, and grapefruit ade manufacturing chains.
- Added cold water, sparkling water, ice, cold cup, lemon syrup, and grapefruit syrup generators with production and reuse cooldowns.
- Added persistent inventory expansion and late-game grinder automation.
- Rebuilt the cafe workshop with detailed speed, storage, and automation upgrades.
- Added signed-in Supabase upgrade loading and upsert synchronization.
- Added profile imagery to the cafe hub.
- Added Unity Editor OAuth loopback handling while preserving native deep links.
- Expanded automated gameplay and EditMode rule coverage.

### 0.2.0-alpha

- Migrated the prototype from React to Unity.
- Switched from character movement to direct mouse interaction and inventory drag-and-drop.
- Added the cafe map, fixed equipment, audio settings, stage selection, social login, and cloud progress foundation.
