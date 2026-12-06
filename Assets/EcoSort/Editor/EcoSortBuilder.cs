using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace EcoSort.EditorTools
{
    /// <summary>
    /// Menu "EcoSort": generates the three stage scenes (01_Classroom, 02_Gallery, 03_Challenge)
    /// with an XR rig, teleport floors, signs, bins, exhibits, the quiz board and the sorting game.
    ///
    /// Items come from the database filled by "EcoSort > 1  Import Item Models".
    /// Re-running "Build All Stage Scenes" OVERWRITES the scenes, so once the team starts decorating
    /// a scene by hand, stop re-running the builder for that scene.
    /// </summary>
    public static partial class EcoSortBuilder
    {
        const string Root = "Assets/EcoSort";
        const string DataDir = Root + "/Data";
        const string MaterialDir = Root + "/Materials";
        const string SceneDir = Root + "/Scenes";
        const string GeneratedDir = Root + "/Generated";
        const string DatabasePath = DataDir + "/WasteItemDatabase.asset";

        // ---- Stage 3 layout (metres). Change these, then run "Build All Stage Scenes" again.
        const float ChallengeTableHeight = 0.45f;                            // height of the table top
        static readonly Vector2 ChallengeTableSize = new Vector2(3.2f, 1.2f); // width (x), depth (z)
        const float ChallengeTableCenterZ = 1.2f;                            // player starts at z = -0.2
        const float ChallengeBinGap = 1.5f;                                  // distance from the table's far edge to the bins
        const float ChallengeBinGapBetween = 0.3f;                           // free space between neighbouring bins
        // Bin size for Stage 3: Assets/EcoSort/Data/EcoSortSettings > Challenge Bin Size

        // ---- Stage 2 layout
        const int GalleryColumns = 3;          // pedestals per row in each zone
        const float GalleryColumnGap = 2f;     // metres between pedestals in a row
        const float GalleryRowGap = 2.4f;      // metres between rows
        const float GalleryFirstRowZ = 5.6f;

        // The quick-sort button (change it here, then Build All; or per scene on Gameplay > QuickSorter).
        const QuickSortButton QuickSortKey = QuickSortButton.B;
        static string QuickKey => QuickSorter.ButtonLabel(QuickSortKey);

        static string ControlsText =>
            "<b>Controls (Meta Quest 3)</b>\n" +
            "Left stick: move\n" +
            "Right stick: push forward to teleport, left/right to turn\n" +
            "Grip: grab objects   Trigger: press board buttons\n" +
            $"Stage 3 quick sort: {QuickKey} = select / send to bin, {QuickKey} at empty space = cancel\n" +
            "Walk into a green gate to change stage\n" +
            $"<size=80%>(Editor testing: keys 1 / 2 / 3, R = new round, E = {QuickKey}, Q = cancel)</size>";

        static EcoSortSettings settings;

        // ------------------------------------------------------------------ menus

        [MenuItem("EcoSort/2  Build All Stage Scenes (overwrites)", priority = 2)]
        public static void BuildAllScenes()
        {
            if (!CheckPrerequisites(showDialog: true)) return;

            var database = AssetDatabase.LoadAssetAtPath<WasteItemDatabase>(DatabasePath);
            if (database == null || database.items.Count(i => i != null) == 0)
            {
                EditorUtility.DisplayDialog("EcoSort",
                    "The item database is empty.\n\nPut your models in Assets/EcoSort/Art/Items/<Recycling|Organics|Trash> " +
                    "and run EcoSort > 1  Import Item Models first.", "OK");
                return;
            }

            if (!EnsureTeleportLayer() &&
                !EditorUtility.DisplayDialog("EcoSort",
                    "The interaction layer 'Teleport' is missing and could not be added automatically, so teleporting will NOT work.\n\n" +
                    "Fix: Project Settings > XR Plug-in Management > XR Interaction Toolkit > Interaction Layer Settings: " +
                    "type 'Teleport' into User Layer 31, then build again.",
                    "Build anyway", "Cancel"))
                return;

            if (!EditorUtility.DisplayDialog("EcoSort",
                    "This creates (or OVERWRITES) 01_Classroom, 02_Gallery and 03_Challenge in Assets/EcoSort/Scenes.\n\nContinue?",
                    "Build", "Cancel"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            settings = EcoSortItemImporter.LoadOrCreateSettings();
            EnsureFolder(SceneDir);
            EnsureFolder(MaterialDir);
            EnsureFolder(GeneratedDir);
            missingTypeWarned.Clear();

            var paths = new List<string>
            {
                BuildClassroom(),
                BuildGallery(),
                BuildChallenge()
            };

            EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            AssetDatabase.SaveAssets();

            var builtDatabase = LoadDatabase();
            int withModel = builtDatabase.items.Count(i => i != null && i.modelPrefab != null);
            Debug.Log($"[EcoSort] Items used: {builtDatabase.items.Count(i => i != null)} ({withModel} with a model). " +
                      "If items are missing, run EcoSort > Diagnose Items in 02_Gallery.");
            EditorSceneManager.OpenScene(paths[0]);
            Debug.Log("[EcoSort] Built 3 stage scenes and added them to the build scene list. Opened 01_Classroom.");
        }

        /// <summary>Rebuilds only 03_Challenge, leaving the hand-edited classroom and gallery untouched.</summary>
        [MenuItem("EcoSort/3  Rebuild Stage 3 Only (overwrites 03_Challenge)", priority = 3)]
        public static void BuildChallengeOnly()
        {
            if (!CheckPrerequisites(showDialog: true)) return;
            var database = AssetDatabase.LoadAssetAtPath<WasteItemDatabase>(DatabasePath);
            if (database == null || database.items.Count(i => i != null) == 0)
            {
                EditorUtility.DisplayDialog("EcoSort", "The item database is empty. Run EcoSort > 1  Import Item Models first.", "OK");
                return;
            }
            EnsureTeleportLayer();
            if (!EditorUtility.DisplayDialog("EcoSort",
                    "This rebuilds ONLY 03_Challenge (Stage 3). Changes made by hand in that scene are lost.\n" +
                    "01_Classroom and 02_Gallery are not touched.\n\nContinue?", "Rebuild Stage 3", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            settings = EcoSortItemImporter.LoadOrCreateSettings();
            EnsureFolder(SceneDir);
            EnsureFolder(MaterialDir);
            missingTypeWarned.Clear();

            string path = BuildChallenge();
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(sc => sc.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[EcoSort] Rebuilt 03_Challenge with bins of size " + settings.challengeBinSize + " m.");
        }

        /// <summary>
        /// Item assets are data (ScriptableObjects), so they cannot be dragged into a scene.
        /// Select one or more of them in Assets/EcoSort/Data/Items and use this to create grabbable objects.
        /// </summary>
        [MenuItem("EcoSort/Place Selected Items in Scene", priority = 10)]
        [MenuItem("Assets/EcoSort/Place in Scene (grabbable)", priority = 0)]
        public static void PlaceSelectedItems()
        {
            var selected = Selection.GetFiltered<WasteItemData>(SelectionMode.Assets);
            if (selected.Length == 0)
            {
                EditorUtility.DisplayDialog("EcoSort",
                    "Select one or more item assets in Assets/EcoSort/Data/Items first, then run this again.", "OK");
                return;
            }

            materialCache.Clear();
            Vector3 spot = FindPlacementSpot();
            var created = new List<UnityEngine.Object>();
            for (int i = 0; i < selected.Length; i++)
            {
                var go = CreateItem(selected[i], null, spot + Vector3.right * (0.35f * i), ItemMode.Grabbable);
                Undo.RegisterCreatedObjectUndo(go, "Place waste item");
                created.Add(go);
            }

            Selection.objects = created.ToArray();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
            Debug.Log($"[EcoSort] Placed {created.Count} item(s) on the surface at the centre of the Scene view. Use W to move them.");
        }

        /// <summary>
        /// The surface (floor, table...) in the middle of the Scene view. Falls back to the floor
        /// in front of the XR rig, so items never end up floating or below the floor.
        /// </summary>
        static Vector3 FindPlacementSpot()
        {
            Physics.SyncTransforms();
            var view = SceneView.lastActiveSceneView;
            if (view != null && view.camera != null)
            {
                var cam = view.camera.transform;
                if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, 100f, ~0, QueryTriggerInteraction.Ignore))
                    return hit.point + Vector3.up * 0.01f;
            }

            var main = Camera.main;
            if (main != null)
            {
                Vector3 ahead = main.transform.position + Vector3.ProjectOnPlane(main.transform.forward, Vector3.up).normalized * 1f;
                return new Vector3(ahead.x, 0.01f, ahead.z);
            }
            return new Vector3(0f, 0.01f, 1f);
        }

        /// <summary>Puts every TeleportationArea in the open scene on the 'Teleport' interaction layer.</summary>
        [MenuItem("EcoSort/Fix Teleport in Open Scene", priority = 11)]
        public static void FixTeleportInOpenScene()
        {
            EnsureTeleportLayer();
            if (GetTeleportLayerMask(out object mask) == 0)
            {
                EditorUtility.DisplayDialog("EcoSort",
                    "The interaction layer 'Teleport' does not exist yet.\n\n" +
                    "Project Settings > XR Plug-in Management > XR Interaction Toolkit > Interaction Layer Settings: " +
                    "type 'Teleport' into User Layer 31, then run this again.", "OK");
                return;
            }

            var areaType = FindXriType("TeleportationArea");
            var property = areaType?.GetProperty("interactionLayers");
            if (property == null || !property.CanWrite) return;

            int count = 0;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var area in root.GetComponentsInChildren(areaType, true))
                {
                    Undo.RecordObject(area, "Fix teleport layer");
                    property.SetValue(area, mask);
                    EditorUtility.SetDirty(area);
                    count++;
                }
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("EcoSort",
                $"Set {count} teleport floor(s) to the 'Teleport' layer.\nSave the scene (Ctrl+S) and repeat for the other two scenes.", "OK");
        }

        [MenuItem("EcoSort/Check Setup", priority = 20)]
        public static void CheckSetupMenu()
        {
            if (CheckPrerequisites(showDialog: false))
                EditorUtility.DisplayDialog("EcoSort", "Setup looks good. Details are in the Console.", "OK");
            else
                EditorUtility.DisplayDialog("EcoSort", "Something is missing. See the Console for what to fix.", "OK");
        }

        static bool CheckPrerequisites(bool showDialog)
        {
            bool ok = true;

            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                ok = false;
                Report(showDialog, "TextMeshPro essentials are not imported.\n\nWindow > TextMeshPro > Import TMP Essential Resources");
            }
            else Debug.Log("[EcoSort] OK: TextMeshPro essentials found.");

            if (FindXriType("XRGrabInteractable") == null || FindXriType("TeleportationArea") == null)
            {
                ok = false;
                Report(showDialog, "XR Interaction Toolkit was not found.\n\nInstall it in Window > Package Manager.");
            }
            else Debug.Log("[EcoSort] OK: XR Interaction Toolkit found.");

            if (FindRigPrefab() == null)
                Debug.LogWarning("[EcoSort] XRI Starter Assets rig not found. Import it: Package Manager > XR Interaction Toolkit > Samples > Starter Assets. " +
                                 "Without it the scenes get a plain camera (no VR controls).");
            else Debug.Log($"[EcoSort] OK: XR rig prefab found: {AssetDatabase.GetAssetPath(FindRigPrefab())}");

            if (GetTeleportLayerMask(out _) == 0)
                Debug.LogWarning("[EcoSort] Interaction layer 'Teleport' is not defined yet (Build All adds it automatically).");
            else Debug.Log("[EcoSort] OK: 'Teleport' interaction layer exists.");

            if (Shader.Find("Universal Render Pipeline/Lit") == null)
                Debug.LogWarning("[EcoSort] URP Lit shader not found. Create the project from the 'Universal 3D' template.");

            var database = AssetDatabase.LoadAssetAtPath<WasteItemDatabase>(DatabasePath);
            Debug.Log(database == null
                ? "[EcoSort] No item database yet. Run EcoSort > 1  Import Item Models."
                : $"[EcoSort] Item database: {database.items.Count(i => i != null)} items.");

            return ok;
        }

        static void Report(bool showDialog, string message)
        {
            Debug.LogError("[EcoSort] " + message.Replace("\n\n", " "));
            if (showDialog) EditorUtility.DisplayDialog("EcoSort: setup needed", message, "OK");
        }

        // ------------------------------------------------------------------ Stage 1: classroom

        static string BuildClassroom()
        {
            var scene = NewScene();
            var env = new GameObject("Environment").transform;
            var props = new GameObject("Props").transform;

            var floor = Mat("Floor_Wood", new Color(0.55f, 0.42f, 0.30f));
            var wall = Mat("Wall_Cream", new Color(0.93f, 0.91f, 0.85f));
            var ceiling = Mat("Ceiling_White", new Color(0.95f, 0.95f, 0.95f));
            var wood = Mat("Desk_Wood", new Color(0.72f, 0.56f, 0.38f));
            var chair = Mat("Chair_Blue", new Color(0.25f, 0.35f, 0.55f));
            var board = Mat("Board_Green", new Color(0.10f, 0.25f, 0.18f));
            var dark = Mat("Frame_Dark", new Color(0.12f, 0.12f, 0.13f));
            var signLight = Mat("Sign_Light", new Color(0.97f, 0.97f, 0.95f));

            // Room: x -5..5, z 0..12, height 3.2
            BuildRoom(env, -5f, 5f, 0f, 12f, 3.2f, floor, wall, ceiling);

            // Blackboard with the rules (left part of the front wall)
            Box("Blackboard", props, new Vector3(-1.3f, 1.75f, 11.95f), new Vector3(5.2f, 2.3f, 0.05f), board);
            BuildPagedBlackboard(props, new Vector3(-1.3f, 1.75f, 11.91f), Vector3.forward);

            // Video screen (right part of the front wall). Assign a clip to the VideoPlayer later.
            Box("ScreenFrame", props, new Vector3(3.35f, 1.75f, 11.95f), new Vector3(2.9f, 1.7f, 0.05f), dark);
            var renderTexture = LoadOrCreateRenderTexture($"{GeneratedDir}/ClassroomVideo.renderTexture");
            var screenMat = Mat("VideoScreen", Color.white, unlit: true);
            screenMat.mainTexture = renderTexture;
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "VideoScreen";
            screen.transform.SetParent(props, false);
            screen.transform.SetPositionAndRotation(new Vector3(3.35f, 1.75f, 11.92f), Quaternion.identity);
            screen.transform.localScale = new Vector3(2.72f, 1.53f, 1f);
            UnityEngine.Object.DestroyImmediate(screen.GetComponent<Collider>());
            screen.GetComponent<Renderer>().sharedMaterial = screenMat;
            var video = screen.AddComponent<VideoPlayer>();
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = renderTexture;
            video.playOnAwake = false;
            video.isLooping = false;
            video.source = VideoSource.VideoClip;
            video.audioOutputMode = VideoAudioOutputMode.Direct;
            BuildVideoControls(props, video, new Vector3(3.35f, 1.75f, 11.92f), new Vector2(2.72f, 1.53f));
            Text("ScreenTitle", props, new Vector3(3.35f, 2.85f, 11.92f), Quaternion.identity,
                new Vector2(2.8f, 0.3f), "<b>Video: How to sort your waste</b>", new Color(0.15f, 0.15f, 0.15f), 1.2f);

            // Desks and chairs facing the board
            float[] rows = { 4.5f, 6.5f, 8.5f };
            float[] cols = { -3f, -1f, 1f, 3f };
            foreach (float z in rows)
                foreach (float x in cols)
                    Desk(props, new Vector3(x, 0f, z), wood, chair);

            Box("TeacherDesk", props, new Vector3(0f, 0.4f, 10.4f), new Vector3(1.6f, 0.8f, 0.7f), wood);
            Box("Bookshelf", props, new Vector3(-4.78f, 0.9f, 6f), new Vector3(0.4f, 1.8f, 2f), wood);

            // Small example bins in the front-left corner
            Bin(props, new Vector3(-4.3f, 0f, 10.9f), Vector3.forward, WasteCategory.Recycling, false, 0.75f);
            Bin(props, new Vector3(-3.5f, 0f, 10.9f), Vector3.forward, WasteCategory.Organics, false, 0.75f);
            Bin(props, new Vector3(-2.7f, 0f, 10.9f), Vector3.forward, WasteCategory.Trash, false, 0.75f);

            Sign("ControlsSign", props, new Vector3(-3.2f, 1.45f, 3.4f), new Vector3(-3.2f, 0f, 1.2f),
                new Vector2(1.3f, 0.75f), ControlsText, signLight, new Color(0.1f, 0.1f, 0.1f), 1f);

            Portal(props, new Vector3(4.3f, 0f, 6f), Vector3.right, SceneLoader.Stage2, "Next: Stage 2\nExhibition Hall");

            var lights = new GameObject("Lighting").transform;
            PointLight(lights, new Vector3(0f, 2.9f, 4f), 9f, 2f);
            PointLight(lights, new Vector3(0f, 2.9f, 9f), 9f, 2f);

            PlaceRig(new Vector3(0f, 0f, 2.2f), 0f);
            AddHotkeys();

            return SaveScene(scene, SceneLoader.Stage1);
        }

        static void Desk(Transform parent, Vector3 floorPos, Material wood, Material chair)
        {
            var desk = new GameObject("Desk").transform;
            desk.SetParent(parent, false);
            desk.position = floorPos;
            Box("Top", desk, floorPos + new Vector3(0f, 0.75f, 0f), new Vector3(1.1f, 0.05f, 0.55f), wood);
            Box("SideL", desk, floorPos + new Vector3(-0.5f, 0.36f, 0f), new Vector3(0.05f, 0.72f, 0.5f), wood);
            Box("SideR", desk, floorPos + new Vector3(0.5f, 0.36f, 0f), new Vector3(0.05f, 0.72f, 0.5f), wood);
            Box("ChairSeat", desk, floorPos + new Vector3(0f, 0.45f, -0.55f), new Vector3(0.45f, 0.05f, 0.45f), chair);
            Box("ChairBase", desk, floorPos + new Vector3(0f, 0.21f, -0.55f), new Vector3(0.38f, 0.42f, 0.38f), chair);
            Box("ChairBack", desk, floorPos + new Vector3(0f, 0.72f, -0.76f), new Vector3(0.45f, 0.5f, 0.04f), chair);
        }

        // ------------------------------------------------------------------ Stage 2: exhibition hall

        static string BuildGallery()
        {
            var scene = NewScene();
            // Load the database AFTER creating the scene: opening a new scene unloads assets that no scene
            // uses, which empties references loaded earlier (that is why items went missing before).
            var database = LoadDatabase();
            var env = new GameObject("Environment").transform;
            var exhibits = new GameObject("Exhibits").transform;
            var lights = new GameObject("Lighting").transform;

            var floor = Mat("Floor_Gallery", new Color(0.78f, 0.78f, 0.78f));
            var wall = Mat("Wall_White", new Color(0.97f, 0.97f, 0.97f));
            var ceiling = Mat("Ceiling_White", new Color(0.95f, 0.95f, 0.95f));
            var pedestal = Mat("Pedestal_White", new Color(0.92f, 0.92f, 0.90f));
            var plaque = Mat("Plaque_Dark", new Color(0.15f, 0.15f, 0.17f));
            var signLight = Mat("Sign_Light", new Color(0.97f, 0.97f, 0.95f));

            var categories = new[] { WasteCategory.Recycling, WasteCategory.Organics, WasteCategory.Trash };
            float[] zoneX = { -7.5f, 0f, 7.5f };

            // Depth of the hall follows the number of items: zones in front, quiz area at the back.
            int maxRows = categories.Max(c => Mathf.Max(1, Mathf.CeilToInt(database.ByCategory(c).Count / (float)GalleryColumns)));
            float lastRowZ = GalleryFirstRowZ + (maxRows - 1) * GalleryRowGap;
            float zoneEndZ = lastRowZ + 1.3f;
            float hallEndZ = zoneEndZ + 4.5f;

            BuildRoom(env, -11.5f, 11.5f, 0f, hallEndZ, 4f, floor, wall, ceiling);

            for (int c = 0; c < categories.Length; c++)
            {
                var category = categories[c];
                float cx = zoneX[c];
                var zone = new GameObject($"Zone_{WasteCategoryInfo.Label(category)}").transform;
                zone.SetParent(exhibits, false);

                // Coloured floor area (no collider, so the teleport ray still hits the main floor)
                var zoneMat = Mat($"Zone_{category}", WasteCategoryInfo.Tint(category) * 0.9f + Color.white * 0.1f);
                var area = GameObject.CreatePrimitive(PrimitiveType.Quad);
                area.name = "FloorArea";
                area.transform.SetParent(zone, false);
                float areaStart = 4.1f;
                area.transform.SetPositionAndRotation(new Vector3(cx, 0.005f, (areaStart + zoneEndZ) / 2f), Quaternion.Euler(90f, 0f, 0f));
                area.transform.localScale = new Vector3(6.5f, zoneEndZ - areaStart, 1f);
                UnityEngine.Object.DestroyImmediate(area.GetComponent<Collider>());
                area.GetComponent<Renderer>().sharedMaterial = zoneMat;

                // Entrance title and bin
                var titleMat = Mat($"Sign_{category}", WasteCategoryInfo.Tint(category));
                Sign("Title", zone, new Vector3(cx, 2.6f, 3.1f), Vector3.forward, new Vector2(2.6f, 0.75f),
                    $"<b>{WasteCategoryInfo.Label(category).ToUpper()}</b>\n<size=60%>{WasteCategoryInfo.CartDescription(category)}</size>",
                    titleMat, Color.white, 3f);
                Bin(zone, new Vector3(cx - 2.3f, 0f, 3.4f), Vector3.forward, category, false, 1f);

                // Pedestals: 3 per row, then the next row behind
                var items = database.ByCategory(category);
                for (int k = 0; k < items.Count; k++)
                {
                    var data = items[k];
                    float x = cx + (k % GalleryColumns - (GalleryColumns - 1) / 2f) * GalleryColumnGap;
                    float z = GalleryFirstRowZ + (k / GalleryColumns) * GalleryRowGap;

                    var stand = new GameObject($"Exhibit_{data.itemId}").transform;
                    stand.SetParent(zone, false);

                    Box("Pedestal", stand, new Vector3(x, 0.5f, z), new Vector3(0.6f, 1f, 0.6f), pedestal);
                    var exhibit = CreateItem(data, stand, new Vector3(x, 1f, z), ItemMode.Exhibit);
                    exhibit.transform.localScale *= 1.4f; // a bit larger so it is easy to see
                    SnapBottomTo(exhibit, new Vector3(x, 1.02f, z));

                    Sign("Plaque", stand, new Vector3(x, 0.62f, z - 0.34f), Vector3.forward,
                        new Vector2(0.56f, 0.5f),
                        $"<b>{data.displayName}</b>\n<size=65%>{data.explanation}</size>",
                        plaque, Color.white, 0.5f);

                    SpotLight(lights, new Vector3(x, 3.8f, z), 3.4f, 40f, 3f);
                }
            }

            // Quiz station at the far end
            BuildQuizBoard(exhibits, new Vector3(0f, 1.55f, hallEndZ - 0.35f), Vector3.forward);

            Sign("ControlsSign", exhibits, new Vector3(-2.6f, 1.45f, 2.2f), new Vector3(-2.6f, 0f, 0.7f),
                new Vector2(1.3f, 0.75f), ControlsText, signLight, new Color(0.1f, 0.1f, 0.1f), 1f);
            Sign("WelcomeSign", exhibits, new Vector3(2.6f, 1.45f, 2.2f), new Vector3(2.6f, 0f, 0.7f),
                new Vector2(1.3f, 0.75f),
                "<b>Exhibition Hall</b>\nWalk through the three zones.\nGrab an item to look closer; it returns to its pedestal.\n" +
                "The <b>Quiz Station</b> is at the back of the hall.",
                signLight, new Color(0.1f, 0.1f, 0.1f), 1f);

            Portal(exhibits, new Vector3(9.8f, 0f, hallEndZ - 1.3f), Vector3.forward, SceneLoader.Stage3, "Next: Stage 3\nSorting Challenge");
            Portal(exhibits, new Vector3(-10.4f, 0f, 1.5f), Vector3.left, SceneLoader.Stage1, "Back: Stage 1\nClassroom");

            float midZ = (GalleryFirstRowZ + lastRowZ) / 2f;
            PointLight(lights, new Vector3(-7.5f, 3.6f, midZ), 12f, 1.2f);
            PointLight(lights, new Vector3(0f, 3.6f, midZ), 12f, 1.2f);
            PointLight(lights, new Vector3(7.5f, 3.6f, midZ), 12f, 1.2f);
            PointLight(lights, new Vector3(0f, 3.6f, hallEndZ - 2f), 8f, 1.5f);

            PlaceRig(new Vector3(0f, 0f, 1.5f), 0f);
            AddHotkeys();

            return SaveScene(scene, SceneLoader.Stage2);
        }

        // ------------------------------------------------------------------ Stage 3: sorting challenge

        static string BuildChallenge()
        {
            var scene = NewScene();
            // Load the database AFTER creating the scene: opening a new scene unloads assets that no scene
            // uses, which empties references loaded earlier (that is why items went missing before).
            var database = LoadDatabase();
            var env = new GameObject("Environment").transform;
            var props = new GameObject("Props").transform;
            var gameRoot = new GameObject("Gameplay").transform;
            var lights = new GameObject("Lighting").transform;

            var floor = Mat("Floor_Tile", new Color(0.82f, 0.80f, 0.76f));
            var wall = Mat("Wall_Kitchen", new Color(0.90f, 0.94f, 0.92f));
            var ceiling = Mat("Ceiling_White", new Color(0.95f, 0.95f, 0.95f));
            var counter = Mat("Counter_Grey", new Color(0.85f, 0.85f, 0.86f));
            var cabinet = Mat("Cabinet_Teal", new Color(0.35f, 0.58f, 0.58f));
            var wood = Mat("Desk_Wood", new Color(0.72f, 0.56f, 0.38f));
            var signLight = Mat("Sign_Light", new Color(0.97f, 0.97f, 0.95f));

            // Kitchen: x -5..5, z -2..8, height 3
            BuildRoom(env, -5f, 5f, -2f, 8f, 3f, floor, wall, ceiling);
            Box("Counter", props, new Vector3(0f, 0.45f, 7.65f), new Vector3(8f, 0.9f, 0.6f), counter);
            Box("UpperCabinets", props, new Vector3(0f, 2.05f, 7.8f), new Vector3(8f, 0.7f, 0.35f), cabinet);
            Box("Fridge", props, new Vector3(4.4f, 1f, 7.25f), new Vector3(0.9f, 2f, 0.75f), counter);

            // Table (size and height: see the Challenge* constants at the top of this file)
            float topY = ChallengeTableHeight;
            float halfW = ChallengeTableSize.x / 2f, halfD = ChallengeTableSize.y / 2f;
            var table = new GameObject("Table").transform;
            table.SetParent(props, false);
            Box("TableTop", table, new Vector3(0f, topY - 0.025f, ChallengeTableCenterZ),
                new Vector3(ChallengeTableSize.x, 0.05f, ChallengeTableSize.y), wood);
            float legHeight = topY - 0.05f;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Box("TableLeg", table,
                        new Vector3(sx * (halfW - 0.08f), legHeight / 2f, ChallengeTableCenterZ + sz * (halfD - 0.08f)),
                        new Vector3(0.06f, legHeight, 0.06f), wood);

            // Spots on the table for one round (2 rows)
            int perRound = Mathf.Max(1, settings != null ? settings.itemsPerRound : 10);
            int columns = Mathf.CeilToInt(perRound / 2f);
            var slotRoot = new GameObject("ItemSlots").transform;
            slotRoot.SetParent(gameRoot, false);
            var slots = new List<Transform>();
            for (int i = 0; i < perRound; i++)
            {
                int col = i % columns, row = i / columns;
                float x = columns > 1 ? Mathf.Lerp(-halfW + 0.3f, halfW - 0.3f, col / (float)(columns - 1)) : 0f;
                float z = ChallengeTableCenterZ + (row == 0 ? -1f : 1f) * halfD * 0.45f;
                var slot = new GameObject($"Slot_{i + 1}").transform;
                slot.SetParent(slotRoot, false);
                slot.position = new Vector3(x, topY, z);
                slots.Add(slot);
            }

            // Every item in the database, inactive. The game picks a random set each round.
            var poolRoot = new GameObject("ItemPool").transform;
            poolRoot.SetParent(gameRoot, false);
            var pool = new List<WasteItem>();
            foreach (var data in database.items.Where(d => d != null))
            {
                var go = CreateItem(data, poolRoot, new Vector3(0f, topY, ChallengeTableCenterZ), ItemMode.Grabbable);
                go.SetActive(false);
                pool.Add(go.GetComponent<WasteItem>());
            }

            // Three working bins in front of the table
            Vector3 binSize = settings != null ? settings.challengeBinSize : new Vector3(1.0f, 0.85f, 0.9f);
            float binSpacing = binSize.x + ChallengeBinGapBetween;
            float binZ = ChallengeTableCenterZ + halfD + ChallengeBinGap + binSize.z / 2f;
            Bin(gameRoot, new Vector3(-binSpacing, 0f, binZ), Vector3.forward, WasteCategory.Recycling, true, 1f, binSize);
            Bin(gameRoot, new Vector3(0f, 0f, binZ), Vector3.forward, WasteCategory.Organics, true, 1f, binSize);
            Bin(gameRoot, new Vector3(binSpacing, 0f, binZ), Vector3.forward, WasteCategory.Trash, true, 1f, binSize);

            // Scoreboard with results screen, status lamps and sound
            var game = gameRoot.gameObject.AddComponent<ChallengeGame>();
            game.itemsPerRound = perRound;
            game.pool = pool;
            game.slots = slots;
            BuildScoreboard(gameRoot, game, new Vector3(0f, 1.95f, binZ + binSize.z / 2f + 0.9f), Vector3.forward);

            // Quick sort: point + A to select, point at a bin + A to send it there
            var sorter = gameRoot.gameObject.AddComponent<QuickSorter>();
            sorter.game = game;
            sorter.button = QuickSortKey;
            sorter.lineMaterial = Mat("QuickSort_Line", new Color(1f, 0.85f, 0.2f), unlit: true);
            sorter.markerMaterial = Mat("QuickSort_Marker", new Color(1f, 0.85f, 0.2f), unlit: true);

            Sign("ControlsSign", props, new Vector3(-2.4f, 1.45f, 0.6f), new Vector3(-2.4f, 0f, 0.8f),
                new Vector2(1.3f, 0.75f), ControlsText, signLight, new Color(0.1f, 0.1f, 0.1f), 1f);
            Sign("RulesSign", props, new Vector3(2.4f, 1.5f, 0.6f), new Vector3(2.4f, 0f, 0.8f),
                new Vector2(1.6f, 1.05f),
                $"<b>Sorting Challenge</b>\n{perRound} random items are on the table. Every item counts once: 1 point if it is right.\n\n" +
                "<b>Way 1 - Grab:</b> hold <b>Grip</b>, carry the item to a bin and let go (or throw it).\n\n" +
                $"<b>Way 2 - Quick sort:</b>\n1. Point at an item and press <b>{QuickKey}</b> (or press {QuickKey} while holding one).\n" +
                $"2. Point at a bin and press <b>{QuickKey}</b> again: the item flies in.\nPress <b>{QuickKey}</b> at empty space to cancel.",
                signLight, new Color(0.1f, 0.1f, 0.1f), 1f);

            Portal(props, new Vector3(-4.2f, 0f, -1.2f), Vector3.left, SceneLoader.Stage2, "Back: Stage 2\nExhibition Hall");

            PointLight(lights, new Vector3(0f, 2.7f, 1.5f), 8f, 2f);
            PointLight(lights, new Vector3(0f, 2.7f, 6f), 8f, 1.5f);

            PlaceRig(new Vector3(0f, 0f, -0.2f), 0f);
            AddHotkeys();

            return SaveScene(scene, SceneLoader.Stage3);
        }

        // ------------------------------------------------------------------ building blocks

        static WasteItemDatabase LoadDatabase()
        {
            var database = AssetDatabase.LoadAssetAtPath<WasteItemDatabase>(DatabasePath);
            if (database == null) database = ScriptableObject.CreateInstance<WasteItemDatabase>();
            return database;
        }

        static Scene NewScene()
        {
            materialCache.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // References loaded before the new scene may have been unloaded with the old one: load them again.
            settings = EcoSortItemImporter.LoadOrCreateSettings();
            roundedSprite = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
            return scene;
        }

        static string SaveScene(Scene scene, string sceneName)
        {
            string path = $"{SceneDir}/{sceneName}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        static void BuildRoom(Transform parent, float xMin, float xMax, float zMin, float zMax, float height,
            Material floor, Material wall, Material ceiling)
        {
            const float t = 0.2f;
            float w = xMax - xMin, d = zMax - zMin;
            float cx = (xMin + xMax) / 2f, cz = (zMin + zMax) / 2f;

            var floorObj = Box("Floor", parent, new Vector3(cx, -0.05f, cz), new Vector3(w, 0.1f, d), floor);
            MakeTeleportable(floorObj);

            Box("Wall_North", parent, new Vector3(cx, height / 2f, zMax + t / 2f), new Vector3(w + 2 * t, height, t), wall);
            Box("Wall_South", parent, new Vector3(cx, height / 2f, zMin - t / 2f), new Vector3(w + 2 * t, height, t), wall);
            Box("Wall_East", parent, new Vector3(xMax + t / 2f, height / 2f, cz), new Vector3(t, height, d), wall);
            Box("Wall_West", parent, new Vector3(xMin - t / 2f, height / 2f, cz), new Vector3(t, height, d), wall);
            Box("Ceiling", parent, new Vector3(cx, height + 0.05f, cz), new Vector3(w + 2 * t, 0.1f, d + 2 * t), ceiling);
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Vector3 Flat(Vector3 viewDir)
        {
            Vector3 flat = new Vector3(viewDir.x, 0f, viewDir.z);
            return flat.sqrMagnitude < 1e-6f ? Vector3.forward : flat.normalized;
        }

        /// <summary>A board with text. viewDir = direction the viewer looks when reading it.</summary>
        static GameObject Sign(string name, Transform parent, Vector3 center, Vector3 viewDir, Vector2 size,
            string text, Material board, Color textColor, float maxFontSize)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(center, Quaternion.LookRotation(Flat(viewDir)));

            if (board != null)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = "Board";
                b.transform.SetParent(root.transform, false);
                b.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                b.transform.localScale = new Vector3(size.x + 0.06f, size.y + 0.06f, 0.03f);
                b.GetComponent<Renderer>().sharedMaterial = board;
            }

            var tmp = Text("Text", root.transform, Vector3.zero, Quaternion.identity, size, text, textColor, maxFontSize, local: true);
            tmp.alignment = TextAlignmentOptions.Center;
            return root;
        }

        static TextMeshPro Text(string name, Transform parent, Vector3 position, Quaternion rotation, Vector2 size,
            string text, Color color, float maxFontSize, TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            bool local = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, local ? false : true);
            var tmp = go.AddComponent<TextMeshPro>();
            if (local)
            {
                go.transform.localPosition = position;
                go.transform.localRotation = rotation;
            }
            else
            {
                go.transform.SetPositionAndRotation(position, rotation);
            }
            tmp.rectTransform.sizeDelta = size;
            tmp.text = text;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.05f;
            tmp.fontSizeMax = maxFontSize;
            return tmp;
        }

        /// <summary>
        /// A bin: 5 boxes (walls and bottom) that items can fall into. If EcoSortSettings has a model for this
        /// category, the model is shown instead and the boxes become invisible walls.
        /// Functional bins get a trigger that checks the item, a rim that flashes green/red and a sound.
        /// </summary>
        static GameObject Bin(Transform parent, Vector3 bottomCenter, Vector3 viewDir, WasteCategory category,
            bool functional, float scale, Vector3? sizeOverride = null)
        {
            Vector3 size = (sizeOverride ?? (settings != null ? settings.binSize : new Vector3(0.6f, 0.8f, 0.6f))) * scale;
            float w = size.x, h = size.y, d = size.z;
            const float t = 0.03f;
            var material = Mat($"Bin_{category}", WasteCategoryInfo.Tint(category));
            var model = settings != null ? settings.BinModel(category) : null;

            var root = new GameObject($"Bin_{WasteCategoryInfo.Label(category)}");
            root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(bottomCenter, Quaternion.LookRotation(Flat(viewDir)));

            void Part(string partName, Vector3 localCenter, Vector3 partSize)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = partName;
                p.transform.SetParent(root.transform, false);
                p.transform.localPosition = localCenter;
                p.transform.localScale = partSize;
                p.GetComponent<Renderer>().sharedMaterial = material;
                if (model != null) p.GetComponent<Renderer>().enabled = false; // invisible wall
            }

            Part("Bottom", new Vector3(0f, t / 2f, 0f), new Vector3(w, t, d));
            Part("Front", new Vector3(0f, h / 2f, -d / 2f + t / 2f), new Vector3(w, h, t));
            Part("Back", new Vector3(0f, h / 2f, d / 2f - t / 2f), new Vector3(w, h, t));
            Part("Left", new Vector3(-w / 2f + t / 2f, h / 2f, 0f), new Vector3(t, h, d));
            Part("Right", new Vector3(w / 2f - t / 2f, h / 2f, 0f), new Vector3(t, h, d));

            float top = h;
            if (model != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                visual.name = "Model";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                foreach (var c in visual.GetComponentsInChildren<Collider>(true)) c.enabled = false;

                var bounds = WorldBounds(visual);
                float fit = Mathf.Min(w / Mathf.Max(bounds.size.x, 1e-4f), h / Mathf.Max(bounds.size.y, 1e-4f), d / Mathf.Max(bounds.size.z, 1e-4f));
                visual.transform.localScale *= fit;
                SnapBottomTo(visual, bottomCenter);
                top = WorldBounds(visual).max.y - bottomCenter.y;

                if (settings.tintBinModels)
                    foreach (var r in visual.GetComponentsInChildren<Renderer>())
                        r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();
            }

            Sign("Label", root.transform, root.transform.TransformPoint(new Vector3(0f, top + 0.25f, 0f)), viewDir,
                new Vector2(0.75f, 0.22f), $"<b>{WasteCategoryInfo.Label(category)}</b>", material, Color.white, 1f);

            if (functional)
            {
                // Rim around the opening that flashes green / red
                var lamp = Mat("Lamp", new Color(0.22f, 0.22f, 0.25f), emission: 0.01f);
                var rimParts = new List<Renderer>();
                void Rim(string partName, Vector3 localCenter, Vector3 partSize)
                {
                    var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    p.name = partName;
                    p.transform.SetParent(root.transform, false);
                    p.transform.localPosition = localCenter;
                    p.transform.localScale = partSize;
                    UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
                    var r = p.GetComponent<Renderer>();
                    r.sharedMaterial = lamp;
                    rimParts.Add(r);
                }
                const float rt = 0.035f;
                Rim("RimFront", new Vector3(0f, top + rt / 2f, -d / 2f), new Vector3(w + rt, rt, rt));
                Rim("RimBack", new Vector3(0f, top + rt / 2f, d / 2f), new Vector3(w + rt, rt, rt));
                Rim("RimLeft", new Vector3(-w / 2f, top + rt / 2f, 0f), new Vector3(rt, rt, d + rt));
                Rim("RimRight", new Vector3(w / 2f, top + rt / 2f, 0f), new Vector3(rt, rt, d + rt));

                var glowObj = new GameObject("FlashLight");
                glowObj.transform.SetParent(root.transform, false);
                glowObj.transform.localPosition = new Vector3(0f, top + 0.3f, 0f);
                var glow = glowObj.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.range = 2f;
                glow.shadows = LightShadows.None;

                var rim = root.AddComponent<FeedbackLight>();
                rim.renderers = rimParts.ToArray();
                rim.pointLight = glow;

                var audio = root.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0.8f;

                var trigger = new GameObject("SortTrigger");
                trigger.transform.SetParent(root.transform, false);
                trigger.transform.localPosition = new Vector3(0f, h * 0.45f, 0f);
                var box = trigger.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(w - 2 * t - 0.02f, h * 0.8f, d - 2 * t - 0.02f);

                var sortingBin = trigger.AddComponent<SortingBin>();
                sortingBin.category = category;
                sortingBin.oneAttempt = true;
                sortingBin.rimLight = rim;
                sortingBin.audioSource = audio;
                sortingBin.feedbackText = Text("Feedback", root.transform, new Vector3(0f, top + 0.75f, 0f), Quaternion.identity,
                    new Vector2(1.1f, 0.5f), "", Color.white, 0.6f, local: true);
            }
            return root;
        }

        static void Portal(Transform parent, Vector3 floorPos, Vector3 viewDir, string targetScene, string label)
        {
            var glow = Mat("Portal_Glow", new Color(0.2f, 0.85f, 0.45f), emission: 1.5f);
            var root = new GameObject($"Gate_to_{targetScene}");
            root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(floorPos, Quaternion.LookRotation(Flat(viewDir)));

            void Part(string partName, Vector3 localCenter, Vector3 size, bool collider)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = partName;
                p.transform.SetParent(root.transform, false);
                p.transform.localPosition = localCenter;
                p.transform.localScale = size;
                p.GetComponent<Renderer>().sharedMaterial = glow;
                if (!collider) UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
            }

            Part("PostL", new Vector3(-0.6f, 1.1f, 0f), new Vector3(0.12f, 2.2f, 0.12f), true);
            Part("PostR", new Vector3(0.6f, 1.1f, 0f), new Vector3(0.12f, 2.2f, 0.12f), true);
            Part("Top", new Vector3(0f, 2.25f, 0f), new Vector3(1.32f, 0.12f, 0.12f), true);
            Part("Pad", new Vector3(0f, 0.01f, 0f), new Vector3(1.2f, 0.02f, 1.2f), false);

            var portal = root.AddComponent<ScenePortal>();
            portal.targetScene = targetScene;

            Sign("Label", root.transform, root.transform.TransformPoint(new Vector3(0f, 2.7f, 0f)), viewDir,
                new Vector2(1.6f, 0.4f), label, null, new Color(0.1f, 0.45f, 0.2f), 1.5f);
        }

        /// <summary>A sphere that flashes green/red, with its own point light.</summary>
        static FeedbackLight Lamp(Transform parent, string name, Vector3 position, float diameter)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * diameter;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = Mat("Lamp", new Color(0.22f, 0.22f, 0.25f), emission: 0.01f);

            var lightObj = new GameObject("Light");
            lightObj.transform.SetParent(go.transform, false);
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 3f;
            light.shadows = LightShadows.None;

            var lamp = go.AddComponent<FeedbackLight>();
            lamp.renderers = new[] { go.GetComponent<Renderer>() };
            lamp.pointLight = light;
            return lamp;
        }

        // ------------------------------------------------------------------ waste items

        enum ItemMode
        {
            Grabbable, // Stage 3: physics, can be thrown into bins
            Exhibit    // Stage 2: spins on a pedestal, can be picked up, floats back
        }

        static GameObject CreateItem(WasteItemData data, Transform parent, Vector3 bottomCenter, ItemMode mode)
        {
            GameObject go = null;
            if (data.modelPrefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(data.modelPrefab, parent);
                go.transform.SetPositionAndRotation(bottomCenter, Quaternion.identity);
                if (go.GetComponentsInChildren<Renderer>().Length == 0)
                {
                    Debug.LogWarning($"[EcoSort] {data.displayName}: its prefab has nothing to draw, using a placeholder box. Run EcoSort > Diagnose Items.");
                    UnityEngine.Object.DestroyImmediate(go);
                    go = null;
                }
                else
                {
                    FitToSize(go, data.size);
                    EnsureCollider(go);
                    float largest = WorldBounds(go).size.magnitude;
                    if (largest < 0.02f || largest > 4f)
                        Debug.LogWarning($"[EcoSort] {data.displayName}: unusual size after scaling ({largest:F3} m). Run EcoSort > Diagnose Items.");
                }
            }

            if (go == null)
            {
                go = GameObject.CreatePrimitive(ToPrimitive(data.placeholderShape));
                go.transform.SetParent(parent, true);
                go.transform.position = bottomCenter;
                go.transform.localScale = PrimitiveScale(data.placeholderShape, data.size);
                go.GetComponent<Renderer>().sharedMaterial = Mat($"Item_{data.itemId}", data.placeholderColor);

                // Box colliders keep round placeholders from rolling off the table.
                if (data.placeholderShape != PlaceholderShape.Box)
                {
                    UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                    go.AddComponent<BoxCollider>();
                }
            }

            go.name = data.displayName;
            SnapBottomTo(go, bottomCenter);

            var item = go.AddComponent<WasteItem>();
            item.data = data;

            MakeGrabbable(go, exhibit: mode == ItemMode.Exhibit);
            if (mode == ItemMode.Exhibit) go.AddComponent<ExhibitItem>();
            return go;
        }

        static PrimitiveType ToPrimitive(PlaceholderShape shape)
        {
            switch (shape)
            {
                case PlaceholderShape.Cylinder: return PrimitiveType.Cylinder;
                case PlaceholderShape.Sphere: return PrimitiveType.Sphere;
                case PlaceholderShape.Capsule: return PrimitiveType.Capsule;
                default: return PrimitiveType.Cube;
            }
        }

        // Unity's cylinder and capsule are 2 units tall at scale 1.
        static Vector3 PrimitiveScale(PlaceholderShape shape, Vector3 size)
        {
            if (shape == PlaceholderShape.Cylinder || shape == PlaceholderShape.Capsule)
                return new Vector3(size.x, size.y / 2f, size.z);
            return size;
        }

        static void FitToSize(GameObject go, Vector3 size)
        {
            var bounds = WorldBounds(go);
            float current = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            float target = Mathf.Max(size.x, size.y, size.z);
            if (current > 1e-4f) go.transform.localScale *= target / current;
        }

        static void EnsureCollider(GameObject go)
        {
            if (go.GetComponentInChildren<Collider>() != null) return;
            var bounds = WorldBounds(go);
            var box = go.AddComponent<BoxCollider>();
            Vector3 scale = go.transform.lossyScale;
            box.center = go.transform.InverseTransformPoint(bounds.center);
            // Thin items (paper, plates) still get a collider at least 1 cm thick.
            box.size = new Vector3(
                Mathf.Max(bounds.size.x, 0.01f) / scale.x,
                Mathf.Max(bounds.size.y, 0.01f) / scale.y,
                Mathf.Max(bounds.size.z, 0.01f) / scale.z);
        }

        static void SnapBottomTo(GameObject go, Vector3 bottomCenter)
        {
            var bounds = WorldBounds(go);
            go.transform.position += bottomCenter - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        static Bounds WorldBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        // ------------------------------------------------------------------ XR helpers (via reflection, so XRI 2.x and 3.x both work)

        static readonly Dictionary<string, Type> typeCache = new Dictionary<string, Type>();
        static readonly HashSet<string> missingTypeWarned = new HashSet<string>();

        /// <summary>Finds an XRI component type (e.g. "XRGrabInteractable") using Unity's TypeCache.</summary>
        static Type FindXriType(string simpleName)
        {
            if (typeCache.TryGetValue(simpleName, out var cached)) return cached;
            Type found = TypeCache.GetTypesDerivedFrom<Component>().FirstOrDefault(t =>
                t.Name == simpleName && t.Namespace != null &&
                t.Namespace.StartsWith("UnityEngine.XR.Interaction.Toolkit"));
            typeCache[simpleName] = found;
            return found;
        }

        /// <summary>The InteractionLayerMask struct type, read from TeleportationArea.interactionLayers.</summary>
        static Type FindInteractionLayerMaskType()
        {
            var area = FindXriType("TeleportationArea");
            return area?.GetProperty("interactionLayers")?.PropertyType;
        }

        static Component AddXriComponent(GameObject go, string typeName)
        {
            var type = FindXriType(typeName);
            if (type == null)
            {
                if (missingTypeWarned.Add(typeName))
                    Debug.LogWarning($"[EcoSort] XRI type '{typeName}' not found; skipped.");
                return null;
            }
            // Note: avoid '??' with Unity objects (fake-null in the Editor).
            var existing = go.GetComponent(type);
            if (existing != null) return existing;
            return go.AddComponent(type);
        }

        /// <summary>Sets a public property (or field) by name; enum values may be given as strings. Ignores missing members.</summary>
        static void SetMember(object target, string member, object value)
        {
            if (target == null) return;
            var type = target.GetType();
            try
            {
                var property = type.GetProperty(member, BindingFlags.Public | BindingFlags.Instance);
                if (property != null && property.CanWrite)
                {
                    property.SetValue(target, ConvertValue(value, property.PropertyType));
                    return;
                }
                var field = type.GetField(member, BindingFlags.Public | BindingFlags.Instance);
                if (field != null) field.SetValue(target, ConvertValue(value, field.FieldType));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EcoSort] Could not set {type.Name}.{member}: {e.Message}");
            }
        }

        static object ConvertValue(object value, Type targetType)
        {
            if (targetType.IsEnum && value is string s) return Enum.Parse(targetType, s);
            return value;
        }

        static void MakeTeleportable(GameObject floor)
        {
            var area = AddXriComponent(floor, "TeleportationArea");
            if (area == null) return;

            // The Starter Assets teleport ray only hits objects on the 'Teleport' interaction layer.
            if (GetTeleportLayerMask(out object mask) != 0)
            {
                var property = area.GetType().GetProperty("interactionLayers");
                if (property != null && property.CanWrite) property.SetValue(area, mask);
            }
        }

        static int GetTeleportLayerMask(out object mask)
        {
            mask = null;
            try
            {
                var maskType = FindInteractionLayerMaskType();
                var getMask = maskType?.GetMethod("GetMask", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string[]) }, null);
                if (getMask == null) return 0;
                mask = getMask.Invoke(null, new object[] { new[] { "Teleport" } });
                var valueProperty = maskType.GetProperty("value");
                return valueProperty != null ? (int)valueProperty.GetValue(mask) : 0;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[EcoSort] Could not read the 'Teleport' interaction layer: " + e.Message);
                return 0;
            }
        }

        /// <summary>
        /// Adds the 'Teleport' interaction layer (User Layer 31, like XRI's Project Validation does) if it is missing.
        /// Returns true when the layer exists afterwards.
        /// </summary>
        static bool EnsureTeleportLayer()
        {
            if (GetTeleportLayerMask(out _) != 0) return true;
            try
            {
                var settingsType = TypeCache.GetTypesDerivedFrom<ScriptableObject>().FirstOrDefault(t =>
                    t.Name == "InteractionLayerSettings" && t.Namespace != null &&
                    t.Namespace.StartsWith("UnityEngine.XR.Interaction.Toolkit"));
                if (settingsType == null) return false;

                UnityEngine.Object asset = null;
                string guid = AssetDatabase.FindAssets("t:InteractionLayerSettings").FirstOrDefault();
                if (guid != null) asset = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), settingsType);
                if (asset == null)
                {
                    var instance = settingsType.GetProperty("Instance",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
                    asset = instance?.GetValue(null) as UnityEngine.Object;
                }
                if (asset == null) return false;

                var so = new SerializedObject(asset);
                var names = so.FindProperty("m_LayerNames");
                if (names == null || !names.isArray) return false;
                if (names.arraySize < 32) names.arraySize = 32;

                int index = -1;
                for (int i = 31; i >= 1 && index < 0; i--)
                {
                    string current = names.GetArrayElementAtIndex(i).stringValue;
                    if (string.IsNullOrEmpty(current) || current == "Teleport") index = i;
                }
                if (index < 0) return false;

                names.GetArrayElementAtIndex(index).stringValue = "Teleport";
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
                Debug.Log($"[EcoSort] Added the 'Teleport' interaction layer (User Layer {index}) in {AssetDatabase.GetAssetPath(asset)}.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[EcoSort] Could not add the 'Teleport' interaction layer automatically: " + e.Message);
            }
            return GetTeleportLayerMask(out _) != 0;
        }

        static void MakeGrabbable(GameObject go, bool exhibit)
        {
            var body = go.GetComponent<Rigidbody>();
            if (body == null) body = go.AddComponent<Rigidbody>();
            body.mass = 0.3f;
            body.angularDamping = 2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            if (exhibit)
            {
                body.isKinematic = true;
                body.useGravity = false;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            }
            else
            {
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }

            var grab = AddXriComponent(go, "XRGrabInteractable");
            // Held like a block in Minecraft: snaps to the hand, follows it exactly.
            SetMember(grab, "movementType", "Instantaneous");
            SetMember(grab, "trackPosition", true);
            SetMember(grab, "trackRotation", true);
            SetMember(grab, "useDynamicAttach", false);
            SetMember(grab, "throwOnDetach", !exhibit);
        }

        static GameObject FindRigPrefab()
        {
            // Prefer "XR Interaction Setup" (rig + interaction manager + event system + input actions).
            foreach (string wanted in new[] { "XR Interaction Setup", "XR Origin (XR Rig)" })
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab XR"))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) == wanted)
                        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }
            return null;
        }

        static void PlaceRig(Vector3 position, float yaw)
        {
            var prefab = FindRigPrefab();
            if (prefab != null)
            {
                var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                rig.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            }
            else
            {
                Debug.LogWarning("[EcoSort] No XR rig prefab found, adding a plain camera instead.");
                var cam = new GameObject("Main Camera");
                cam.tag = "MainCamera";
                cam.AddComponent<Camera>();
                cam.AddComponent<AudioListener>();
                cam.transform.SetPositionAndRotation(position + Vector3.up * 1.6f, Quaternion.Euler(0f, yaw, 0f));
            }
            EnsureEventSystem();
        }

        /// <summary>Board buttons need an EventSystem with the XR UI Input Module (the XRI setup prefab usually has one).</summary>
        static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            if (AddXriComponent(go, "XRUIInputModule") == null) go.AddComponent<StandaloneInputModule>();
        }

        static void AddHotkeys()
        {
            new GameObject("SceneHotkeys").AddComponent<SceneHotkeys>();
        }

        // ------------------------------------------------------------------ assets

        static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();

        static Material Mat(string name, Color color, float emission = 0f, bool unlit = false)
        {
            if (materialCache.TryGetValue(name, out var cached)) return cached;

            EnsureFolder(MaterialDir);
            string path = $"{MaterialDir}/{name}.mat";
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find(unlit ? "Unlit/Texture" : "Standard");

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            color.a = 1f;
            material.color = color;
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(material);
            materialCache[name] = material;
            return material;
        }

        static RenderTexture LoadOrCreateRenderTexture(string path)
        {
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt != null) return rt;
            rt = new RenderTexture(1280, 720, 0) { name = Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(rt, path);
            return rt;
        }

        static void PointLight(Transform parent, Vector3 position, float range, float intensity)
        {
            var go = new GameObject("PointLight");
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        static void SpotLight(Transform parent, Vector3 position, float range, float angle, float intensity)
        {
            var go = new GameObject("SpotLight");
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, 0f, 0f));
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.6f;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
