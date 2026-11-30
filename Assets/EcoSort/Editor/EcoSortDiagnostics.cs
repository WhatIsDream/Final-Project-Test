using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSort.EditorTools
{
    /// <summary>
    /// Menu "EcoSort > Diagnose Items": checks the item database, every item prefab and the items in the open scene,
    /// and reports what would make items invisible (no model, no mesh, wrong size, broken material, wrong place).
    /// </summary>
    public static class EcoSortDiagnostics
    {
        const string DatabasePath = "Assets/EcoSort/Data/WasteItemDatabase.asset";

        [MenuItem("EcoSort/Diagnose Items", priority = 21)]
        public static void Diagnose()
        {
            var report = new StringBuilder();
            var problems = new List<string>();

            // ---- database
            var database = AssetDatabase.LoadAssetAtPath<WasteItemDatabase>(DatabasePath);
            if (database == null)
            {
                problems.Add("No database at " + DatabasePath + ". Run EcoSort > 1 Import Item Models.");
            }
            else
            {
                var items = database.items.Where(i => i != null).ToList();
                report.AppendLine($"DATABASE: {items.Count} items ({database.items.Count - items.Count} empty/missing entries). " +
                                  $"Recycling {items.Count(i => i.category == WasteCategory.Recycling)}, " +
                                  $"Organics {items.Count(i => i.category == WasteCategory.Organics)}, " +
                                  $"Trash {items.Count(i => i.category == WasteCategory.Trash)}");
                if (items.Count == 0) problems.Add("The database is empty.");

                // ---- every prefab
                int ok = 0;
                foreach (var data in items)
                {
                    if (data.modelPrefab == null)
                    {
                        problems.Add($"{data.displayName}: Model Prefab is empty.");
                        continue;
                    }

                    var probe = (GameObject)Object.Instantiate(data.modelPrefab);
                    probe.hideFlags = HideFlags.HideAndDontSave;
                    try
                    {
                        string issue = Check(probe, out string detail);
                        report.AppendLine($"  {data.displayName}: {detail}");
                        if (issue != null) problems.Add($"{data.displayName} prefab: {issue}");
                        else ok++;
                    }
                    finally
                    {
                        Object.DestroyImmediate(probe);
                    }
                }
                report.AppendLine($"PREFABS OK: {ok} / {items.Count}");
            }

            // ---- open scene
            var scene = SceneManager.GetActiveScene();
            var sceneItems = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WasteItem>(true)).ToList();
            report.AppendLine($"SCENE '{scene.name}': {sceneItems.Count} WasteItem objects, {sceneItems.Count(i => !i.gameObject.activeInHierarchy)} inactive " +
                              "(Stage 3 items are inactive until Play: that is normal).");
            int shown = 0;
            foreach (var item in sceneItems)
            {
                string issue = Check(item.gameObject, out string detail);
                if (shown < 40) report.AppendLine($"  {item.name} at {item.transform.position.ToString("F2")}: {detail}");
                shown++;
                if (issue != null) problems.Add($"Scene object {item.name}: {issue}");
            }
            if (scene.name == SceneLoader.Stage2 && sceneItems.Count == 0)
                problems.Add("02_Gallery has no items: the build found no items in the database (see above).");

            // ---- output
            string summary = problems.Count == 0
                ? "No problems found."
                : $"{problems.Count} problem(s):\n" + string.Join("\n", problems.Distinct().Take(15)) +
                  (problems.Count > 15 ? "\n..." : "");
            Debug.Log("[EcoSort] DIAGNOSE ITEMS\n" + summary + "\n\n" + report);
            EditorUtility.DisplayDialog("EcoSort: Diagnose Items",
                summary + "\n\nFull report in the Console (click the [EcoSort] DIAGNOSE ITEMS line).", "OK");
        }

        /// <summary>Returns a problem description (or null) and a one-line detail.</summary>
        static string Check(GameObject go, out string detail)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            var filters = go.GetComponentsInChildren<MeshFilter>(true);
            int meshes = filters.Count(f => f.sharedMesh != null) +
                         go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(s => s.sharedMesh != null);
            int enabled = renderers.Count(r => r.enabled && r.gameObject.activeSelf);
            var materials = renderers.SelectMany(r => r.sharedMaterials).ToList();
            int nullMats = materials.Count(m => m == null);
            var shaders = materials.Where(m => m != null).Select(m => m.shader != null ? m.shader.name : "none").Distinct().ToList();

            Bounds bounds = default;
            bool hasBounds = false;
            foreach (var r in renderers)
            {
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
            float largest = hasBounds ? Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) : 0f;

            detail = $"renderers {renderers.Length} (enabled {enabled}), meshes {meshes}, size {largest:F3} m, " +
                     $"scale {go.transform.lossyScale.ToString("F3")}, shaders [{string.Join(", ", shaders)}]" +
                     (nullMats > 0 ? $", EMPTY material slots {nullMats}" : "");

            if (renderers.Length == 0) return "no renderer (nothing to draw)";
            if (meshes == 0) return "renderer has no mesh";
            if (enabled == 0) return "all renderers are disabled";
            if (largest < 0.01f) return $"too small ({largest:F4} m)";
            if (largest > 3f) return $"too big ({largest:F1} m)";
            if (nullMats > 0) return "empty material slot (draws pink or nothing)";
            if (shaders.Any(s => s.Contains("InternalError") || s == "none")) return "broken shader (pink)";
            return null;
        }
    }
}
