# EcoSort VR

A VR app that teaches Minneapolis waste sorting (Recycling / Organics / Trash) in three stages:

| Scene | Stage | What happens |
|---|---|---|
| `01_Classroom` | 1. Learn | Blackboard with the rules and a video screen |
| `02_Gallery` | 2. Explore | Three colour-coded exhibit zones, one item per pedestal, quiz station at the end |
| `03_Challenge` | 3. Test | Grab items from a table and drop them into the right bin; score is shown above the bins |

Team: Harris Li, Kyle Xiong, Xuan Wang

---

## Requirements

- **Unity 6000.6.4f1** (use exactly this version, otherwise the project gets upgraded and causes merge conflicts)
- Universal Render Pipeline (URP), XR Interaction Toolkit + Starter Assets, OpenXR
- Meta Quest 3 with the **Meta Horizon Link** app on a Windows PC (for testing in the Editor)

## Open and test the project

1. Install Unity **6000.6.4f1** with Unity Hub.
   Add the modules **Windows Build Support** and, only if you want to build an APK, **Android Build Support** (with OpenJDK, Android SDK & NDK).
2. Get the project:
   - Git: `git clone <repo-url>`, or
   - Zip: unzip it to a short path without spaces or non-English characters (for example `D:\Unity\EcoSortVR`).
3. Unity Hub > **Add** > **Add project from disk** > select the folder. The first open takes several minutes (Unity rebuilds the `Library` folder).
4. Open `Assets/EcoSort/Scenes/01_Classroom`.
5. On the PC, open **Meta Horizon Link**:
   - Settings > General: turn on **Unknown sources** and set **OpenXR runtime** to Meta Horizon Link.
   - Put on the headset and start Link.
6. Press **Play** in Unity. The scene appears in the headset.

Laptops with two GPUs: in Windows *Settings > System > Display > Graphics*, add `Unity.exe` / `UnityEditor.exe` and set it to **High performance**.

No headset? Enable *Project Settings > XR Plug-in Management > XR Interaction Toolkit > Use XR Device Simulator in scenes*, then use keyboard and mouse.

## Controls (XRI Starter Assets defaults)

| Action | Quest 3 controller |
|---|---|
| Move | Left thumbstick |
| Teleport | Right thumbstick: push forward, aim, release |
| Turn | Right thumbstick left / right |
| Grab | Grip button |
| Change stage | Walk into a green gate |
| Change stage (Editor only) | Keyboard `1` / `2` / `3` |

## Project structure

```
Assets/EcoSort/
  Data/           WasteItemDatabase + one asset per waste item (name, cart, explanation, model)
  Editor/         EcoSortBuilder.cs (menu "EcoSort")
  Generated/      Render texture for the classroom video
  Materials/      Generated materials
  Scenes/         01_Classroom, 02_Gallery, 03_Challenge
  Scripts/        Runtime scripts (items, bins, score, gates)
```

## Waste items and models

All items live in `Assets/EcoSort/Data/Items`. Each item asset has:

- **displayName, category, explanation**: used by signs, the quiz and the bins. Follow the City of Minneapolis rules.
- **modelPrefab**: empty = a coloured placeholder shape. To use a real model, import it, then drag its prefab into this field.
- **size**: real-world size in metres. Models are scaled to fit this size automatically.

## The EcoSort menu

- **EcoSort > 1 Create or Update Item Database**: adds missing items, never overwrites existing ones.
- **EcoSort > 2 Build All Stage Scenes (overwrites)**: regenerates all three scenes from the item data.
  **Warning:** this deletes manual changes in those scenes. Once someone starts decorating a scene by hand, stop using this button for it.
- **EcoSort > Check Setup**: checks TextMeshPro, XRI, the rig prefab and the Teleport layer.

## Team rules for Git

1. One person edits a scene at a time. Owners: `01_Classroom` = Kyle, `02_Gallery` = Kyle, `03_Challenge` = Harris (change this list if roles change).
2. Pull before you start, commit small changes often, and work on your own branch (`feature/...`). Merge to `main` with a pull request.
3. Keep `main` working: it must open and play without errors.
4. Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/` or builds (`.gitignore` already handles this).
5. Tell the team before importing anything larger than 50 MB. Try new asset packs in a separate scratch project first.
6. Keep the repository **private**: some Unity Asset Store assets may not be shared publicly.

## Builds for testers without Unity

**PC VR (easiest)**: File > Build Profiles > Windows > Build. Zip the output folder and share it on Google Drive. Testers start Meta Horizon Link, then run `EcoSortVR.exe`.

**Standalone Quest APK**: File > Build Profiles > Android > Switch Platform. In XR Plug-in Management (Android tab) enable OpenXR and the Meta Quest feature group, then Build. Install the APK with Meta Quest Developer Hub (developer mode required).

## Asset credits

Add every external asset here (name, author, link, license):

| Asset | Author | License | Link |
|---|---|---|---|
| Rojatzo's Garbage Assets | Rojatzo | CC0 | https://rojatzo.itch.io/garbage-assets |
| Plastic Trash Bins | (Asset Store) | Unity Asset Store EULA | https://assetstore.unity.com/packages/3d/props/exterior/plastic-trash-bins-160771 |
| Food Kit | Kenney | CC0 | https://kenney.nl/assets/food-kit |
| Low Poly Food Pack | Quaternius | CC0 | https://opengameart.org/content/low-poly-food-pack |
| Free CC0 Food & Drinks | 3dmodelscc0 | CC0 | https://3dmodelscc0.itch.io/free-cc0-food-drinks |
| CC0 Red Cup | (CGTrader) | CC0 | https://www.cgtrader.com/free-3d-models/food/beverage/cc0-red-cup |

Sorting rules: City of Minneapolis, minneapolismn.gov (Accepted recycling / Accepted organics / Accepted garbage).
