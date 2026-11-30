using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EcoSort.EditorTools
{
    /// <summary>
    /// Menu "EcoSort > 1  Import Item Models".
    ///
    /// Put model files (.fbx / .obj) into Assets/EcoSort/Art/Items/Recycling, /Organics or /Trash and run the menu.
    /// For every model it:
    ///   1. moves the model into its own folder (Items/Organics/Banana/banana.fbx),
    ///   2. creates an editable colour material for it (Items/Organics/Banana/Materials),
    ///   3. creates a clean prefab (centred, real-world size) next to the model,
    ///   4. creates or updates the item data (Data/Items/Organics/banana.asset) and adds it to the database.
    /// Running it again only adds new models; your edits to names, text, colours and prefabs are kept.
    /// The category always follows the folder, so moving a model folder to another category and
    /// re-running the import changes its category.
    /// </summary>
    public static class EcoSortItemImporter
    {
        public const string ItemsArtDir = "Assets/EcoSort/Art/Items";
        const string SharedTextureDir = ItemsArtDir + "/Textures";
        const string DuplicatesDir = "Assets/EcoSort/Art/_Duplicates";
        const string DataItemsDir = "Assets/EcoSort/Data/Items";
        const string DatabasePath = "Assets/EcoSort/Data/WasteItemDatabase.asset";
        public const string SettingsPath = "Assets/EcoSort/Data/EcoSortSettings.asset";

        static readonly string[] ModelExtensions = { ".fbx", ".obj", ".dae", ".3ds", ".blend", ".glb", ".gltf" };
        static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".tga", ".psd", ".tif", ".tiff", ".bmp" };

        // Placeholder items from the first version of the project (they had no 3D models).
        static readonly string[] LegacyPlaceholderIds =
        {
            "plastic_bottle", "soda_can", "glass_bottle", "cardboard_box", "food_can", "milk_carton", "cereal_box",
            "banana_peel", "apple_core", "pizza_box", "used_tissue", "coffee_grounds", "paper_egg_carton",
            "plastic_bag", "foam_container", "foam_egg_carton", "chip_bag", "frozen_food_box", "red_party_cup", "paper_coffee_cup"
        };

        // ------------------------------------------------------------------ menus

        [MenuItem("EcoSort/1  Import Item Models", priority = 1)]
        public static void ImportMenu()
        {
            Import(forceRebuild: false, onlyIds: null);
        }

        [MenuItem("EcoSort/Item Tools/Rebuild ALL Item Prefabs (resets colours and size)", priority = 30)]
        public static void RebuildAllMenu()
        {
            if (!EditorUtility.DisplayDialog("EcoSort",
                    "This recreates every item prefab and its colour materials from the model files.\n" +
                    "Colour changes and prefab edits you made will be lost.\n\nContinue?", "Rebuild", "Cancel"))
                return;
            Import(forceRebuild: true, onlyIds: null);
        }

        [MenuItem("EcoSort/Item Tools/Rebuild Selected Item Prefabs", priority = 31)]
        [MenuItem("Assets/EcoSort/Rebuild Item Prefab (resets colours and size)", priority = 1)]
        public static void RebuildSelectedMenu()
        {
            var selected = Selection.GetFiltered<WasteItemData>(SelectionMode.Assets);
            if (selected.Length == 0)
            {
                EditorUtility.DisplayDialog("EcoSort", "Select item data assets in Assets/EcoSort/Data/Items first.", "OK");
                return;
            }
            Import(forceRebuild: true, onlyIds: new HashSet<string>(selected.Select(s => s.itemId)));
        }

        // ------------------------------------------------------------------ import

        class ModelEntry
        {
            public string path;
            public string key;
            public WasteCategory category;
            public string categoryFolder;
        }

        public static void Import(bool forceRebuild, HashSet<string> onlyIds)
        {
            if (!AssetDatabase.IsValidFolder(ItemsArtDir))
            {
                EnsureFolder(ItemsArtDir + "/Recycling");
                EnsureFolder(ItemsArtDir + "/Organics");
                EnsureFolder(ItemsArtDir + "/Trash");
                EditorUtility.DisplayDialog("EcoSort",
                    "Created Assets/EcoSort/Art/Items/Recycling, Organics and Trash.\n\nPut your model files in these folders and run the import again.", "OK");
                return;
            }

            var log = new StringBuilder();
            var entries = ScanModels(log);
            if (entries.Count == 0)
            {
                EditorUtility.DisplayDialog("EcoSort",
                    "No model files found in Assets/EcoSort/Art/Items/<Recycling|Organics|Trash>.", "OK");
                return;
            }

            int created = 0, updated = 0, prefabs = 0, missingModels = 0;
            var existingData = AllItemData().GroupBy(d => d.itemId).ToDictionary(g => g.Key, g => g.First());

            entries = OrganizeFiles(entries, log);
            AssetDatabase.Refresh();

            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                EditorUtility.DisplayProgressBar("EcoSort", $"Importing {Path.GetFileName(entry.path)}", i / (float)entries.Count);

                string id = ItemId(entry.key);
                if (onlyIds != null && !onlyIds.Contains(id)) continue;

                Known known = KnownItems.TryGetValue(entry.key, out var k) ? k : null;
                PrepareImporter(entry.path);

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(entry.path);
                string folder = Path.GetDirectoryName(entry.path).Replace('\\', '/');
                string displayName = known != null ? known.name : PrettyName(Path.GetFileNameWithoutExtension(entry.path));
                string pascal = Pascal(displayName);
                float size = known != null ? known.size : 0.2f;

                GameObject prefab = null;
                if (model != null)
                {
                    string prefabPath = $"{folder}/{pascal}.prefab";
                    bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                    prefab = BuildPrefab(model, known, folder, pascal, size, prefabPath, forceRebuild);
                    if (!exists || forceRebuild) prefabs++;
                }
                else
                {
                    missingModels++;
                    log.AppendLine($"• {Path.GetFileName(entry.path)}: Unity could not load this model " +
                                   "(a .glb/.gltf needs the glTFast package). The item uses a placeholder box for now.");
                }

                existingData.TryGetValue(id, out var data);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<WasteItemData>();
                    data.itemId = id;
                    data.displayName = displayName;
                    data.category = entry.category;
                    data.difficulty = Difficulty.Easy;
                    data.explanation = Explanation(known, entry.category);
                    data.size = Vector3.one * size;
                    data.placeholderShape = PlaceholderShape.Box;
                    data.placeholderColor = WasteCategoryInfo.Tint(entry.category);
                    data.modelPrefab = prefab;
                    string dir = $"{DataItemsDir}/{WasteCategoryInfo.Label(entry.category)}";
                    EnsureFolder(dir);
                    AssetDatabase.CreateAsset(data, AssetDatabase.GenerateUniqueAssetPath($"{dir}/{id}.asset"));
                    existingData[id] = data;
                    created++;
                }
                else
                {
                    if (data.category != entry.category)
                    {
                        // The model was moved to another category folder: follow the folder.
                        string oldAuto = Explanation(known, data.category);
                        if (string.IsNullOrWhiteSpace(data.explanation) || data.explanation == oldAuto)
                            data.explanation = Explanation(known, entry.category);
                        log.AppendLine($"• {data.displayName}: category changed {data.category} -> {entry.category} (follows its folder).");
                        data.category = entry.category;
                        data.placeholderColor = WasteCategoryInfo.Tint(entry.category);

                        string dir = $"{DataItemsDir}/{WasteCategoryInfo.Label(entry.category)}";
                        EnsureFolder(dir);
                        string oldPath = AssetDatabase.GetAssetPath(data);
                        AssetDatabase.MoveAsset(oldPath, AssetDatabase.GenerateUniqueAssetPath($"{dir}/{Path.GetFileName(oldPath)}"));
                    }
                    if (prefab != null) data.modelPrefab = prefab;
                    if (forceRebuild) data.size = Vector3.one * size;
                    EditorUtility.SetDirty(data);
                    updated++;
                }
            }
            EditorUtility.ClearProgressBar();

            RemoveLegacyPlaceholders(log);
            int total = RebuildDatabase();
            LoadOrCreateSettings();
            AssetDatabase.SaveAssets();

            string summary = $"Items in database: {total}\nNew: {created}   Updated: {updated}   Prefabs built: {prefabs}";
            if (missingModels > 0) summary += $"\nModels Unity could not load: {missingModels}";
            Debug.Log("[EcoSort] Import finished. " + summary.Replace("\n", "  ") + (log.Length > 0 ? "\n" + log : ""));
            EditorUtility.DisplayDialog("EcoSort: import finished",
                summary + (log.Length > 0 ? "\n\nNotes (also in the Console):\n" + Truncate(log.ToString(), 900) : "") +
                "\n\nNext: EcoSort > 2  Build All Stage Scenes.", "OK");
        }

        // ------------------------------------------------------------------ scanning and organising

        static List<ModelEntry> ScanModels(StringBuilder log)
        {
            var found = new List<ModelEntry>();
            foreach (string file in Directory.GetFiles(ItemsArtDir, "*.*", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                if (!ModelExtensions.Contains(Path.GetExtension(path).ToLowerInvariant())) continue;

                string relative = path.Substring(ItemsArtDir.Length + 1);
                string top = relative.Split('/')[0];
                if (!relative.Contains("/") || !TryCategory(top, out var category))
                {
                    log.AppendLine($"• Skipped {relative}: put models inside a Recycling, Organics or Trash folder.");
                    continue;
                }

                found.Add(new ModelEntry
                {
                    path = path,
                    key = Key(Path.GetFileNameWithoutExtension(path)),
                    category = category,
                    categoryFolder = $"{ItemsArtDir}/{top}"
                });
            }

            // Same model saved as .fbx and .obj: keep one (FBX preferred), move the other aside.
            var result = new List<ModelEntry>();
            foreach (var group in found.GroupBy(e => e.key))
            {
                var ordered = group.OrderBy(e => ExtensionRank(e.path)).ToList();
                result.Add(ordered[0]);
                for (int i = 1; i < ordered.Count; i++)
                {
                    string dir = $"{DuplicatesDir}/{WasteCategoryInfo.Label(ordered[i].category)}";
                    EnsureFolder(dir);
                    string target = AssetDatabase.GenerateUniqueAssetPath($"{dir}/{Path.GetFileName(ordered[i].path)}");
                    string error = AssetDatabase.MoveAsset(ordered[i].path, target);
                    if (string.IsNullOrEmpty(error))
                        log.AppendLine($"• Duplicate {Path.GetFileName(ordered[i].path)} moved to {DuplicatesDir} (using {Path.GetFileName(ordered[0].path)}).");
                }
            }
            return result.OrderBy(e => e.category).ThenBy(e => e.key).ToList();
        }

        /// <summary>Models lying directly in a category folder get their own folder (with their .mtl and textures).</summary>
        static List<ModelEntry> OrganizeFiles(List<ModelEntry> entries, StringBuilder log)
        {
            foreach (var entry in entries)
            {
                string folder = Path.GetDirectoryName(entry.path).Replace('\\', '/');
                if (folder != entry.categoryFolder) continue;

                Known known = KnownItems.TryGetValue(entry.key, out var k) ? k : null;
                string baseName = Path.GetFileNameWithoutExtension(entry.path);
                string itemFolder = $"{folder}/{Pascal(known != null ? known.name : PrettyName(baseName))}";
                EnsureFolder(itemFolder);

                foreach (string sibling in Directory.GetFiles(folder))
                {
                    string s = sibling.Replace('\\', '/');
                    if (s.EndsWith(".meta")) continue;
                    string ext = Path.GetExtension(s).ToLowerInvariant();
                    string name = Path.GetFileNameWithoutExtension(s);
                    bool belongs = s == entry.path ||
                                   (ext == ".mtl" && name == baseName) ||
                                   (ImageExtensions.Contains(ext) && name.StartsWith(baseName, StringComparison.OrdinalIgnoreCase));
                    if (!belongs) continue;

                    string target = $"{itemFolder}/{Path.GetFileName(s)}";
                    string error = AssetDatabase.MoveAsset(s, target);
                    if (!string.IsNullOrEmpty(error)) log.AppendLine($"• Could not move {s}: {error}");
                    else if (s == entry.path) entry.path = target;
                }
            }
            return entries;
        }

        static void PrepareImporter(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) return;
            if (!importer.importAnimation && !importer.importCameras && !importer.importLights) return;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------ prefab and materials

        static GameObject BuildPrefab(GameObject model, Known known, string folder, string pascal, float size,
            string prefabPath, bool force)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existing != null && !force) return existing;

            var root = new GameObject(pascal);
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = "Model";
                instance.transform.SetParent(root.transform, false);

                foreach (var c in instance.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
                foreach (var c in instance.GetComponentsInChildren<Camera>(true)) UnityEngine.Object.DestroyImmediate(c);
                foreach (var c in instance.GetComponentsInChildren<Light>(true)) UnityEngine.Object.DestroyImmediate(c);

                AssignMaterials(instance, known, folder, pascal, force);

                // Real-world size, and the root (grab point / spin axis) in the middle of the object.
                var bounds = Bounds(instance);
                float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (largest > 1e-5f) instance.transform.localScale *= size / largest;
                bounds = Bounds(instance);
                instance.transform.position -= bounds.center;

                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void AssignMaterials(GameObject instance, Known known, string folder, string pascal, bool force)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            int slotCount = renderers.Sum(r => r.sharedMaterials.Length);
            string[] colors = known != null && !string.IsNullOrEmpty(known.colors) ? known.colors.Split(',') : new string[0];
            Texture folderTexture = FindTextureIn(folder);
            bool useColormap = colors.Length == 1 && colors[0] == "colormap";

            var made = new Dictionary<string, Material>();
            int slot = 0;
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++, slot++)
                {
                    var source = materials[i];
                    string matName = slotCount <= 1 ? $"M_{pascal}" : $"M_{pascal}_{slot + 1}";

                    bool sourceIsColormap = source != null && source.name.ToLowerInvariant().Contains("colormap");
                    if (useColormap || sourceIsColormap)
                    {
                        var shared = ColormapMaterial();
                        if (shared != null)
                        {
                            materials[i] = shared;
                            continue;
                        }
                    }

                    if (made.TryGetValue(matName, out var already))
                    {
                        materials[i] = already;
                        continue;
                    }

                    Texture texture = source != null ? source.mainTexture : null;
                    if (texture == null) texture = folderTexture;

                    Color color = SourceColor(source);
                    if (texture != null) color = Color.white;
                    else if (colors.Length > 0 && !useColormap)
                    {
                        string c = colors[slot % colors.Length].Trim();
                        if (c != "keep" && ColorUtility.TryParseHtmlString(c, out var parsed)) color = parsed;
                    }

                    materials[i] = MakeMaterial($"{folder}/Materials", matName, color, texture, force);
                    made[matName] = materials[i];
                }
                renderer.sharedMaterials = materials;
            }
        }

        static Color SourceColor(Material source)
        {
            if (source == null) return new Color(0.8f, 0.8f, 0.8f);
            if (source.HasProperty("_BaseColor")) return source.GetColor("_BaseColor");
            if (source.HasProperty("_Color")) return source.color;
            return new Color(0.8f, 0.8f, 0.8f);
        }

        static Material MakeMaterial(string dir, string name, Color color, Texture texture, bool force)
        {
            EnsureFolder(dir);
            string path = $"{dir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null && !force) return material;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;

            color.a = 1f;
            material.color = color;
            material.mainTexture = texture;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.3f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material ColormapMaterial()
        {
            string path = $"{SharedTextureDir}/M_Colormap.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            var texture = AssetDatabase.FindAssets("colormap t:Texture2D", new[] { "Assets/EcoSort/Art" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .FirstOrDefault(t => t != null && t.name.ToLowerInvariant() == "colormap");
            if (texture == null) return null;

            EnsureFolder(SharedTextureDir);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            material.mainTexture = texture;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.25f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>A colour texture inside the item's folder (e.g. Banana_BaseColor.png), if the user added one.</summary>
        static Texture FindTextureIn(string folder)
        {
            var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                .Select(g => AssetDatabase.GUIDToAssetPath(g))
                .Where(p => !Path.GetFileName(p).ToLowerInvariant().Contains("normal") &&
                            !Path.GetFileName(p).ToLowerInvariant().Contains("rough") &&
                            !Path.GetFileName(p).ToLowerInvariant().Contains("metal"))
                .ToList();
            if (textures.Count == 0) return null;

            string best = textures.FirstOrDefault(p =>
            {
                string n = Path.GetFileName(p).ToLowerInvariant();
                return n.Contains("color") || n.Contains("albedo") || n.Contains("diffuse") || n.Contains("base");
            }) ?? textures[0];
            return AssetDatabase.LoadAssetAtPath<Texture2D>(best);
        }

        static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        // ------------------------------------------------------------------ database

        static List<WasteItemData> AllItemData()
        {
            return AssetDatabase.FindAssets("t:WasteItemData")
                .Select(g => AssetDatabase.LoadAssetAtPath<WasteItemData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(d => d != null && !string.IsNullOrEmpty(d.itemId))
                .ToList();
        }

        static void RemoveLegacyPlaceholders(StringBuilder log)
        {
            var legacy = AllItemData().Where(d => LegacyPlaceholderIds.Contains(d.itemId)).ToList();
            if (legacy.Count == 0) return;
            if (!EditorUtility.DisplayDialog("EcoSort",
                    $"Found {legacy.Count} starter placeholder items from the first version (plastic_bottle, banana_peel, ...).\n" +
                    "They are replaced by your new models.\n\nDelete them?", "Delete", "Keep"))
                return;

            foreach (var d in legacy) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(d));
            log.AppendLine($"• Deleted {legacy.Count} old placeholder items.");
        }

        /// <summary>The database lists every item data asset that has a model.</summary>
        static int RebuildDatabase()
        {
            var database = AssetDatabase.LoadAssetAtPath<WasteItemDatabase>(DatabasePath);
            if (database == null)
            {
                EnsureFolder(Path.GetDirectoryName(DatabasePath).Replace('\\', '/'));
                database = ScriptableObject.CreateInstance<WasteItemDatabase>();
                AssetDatabase.CreateAsset(database, DatabasePath);
            }

            database.items = AllItemData()
                .Where(d => d.modelPrefab != null)
                .OrderBy(d => d.category).ThenBy(d => d.displayName)
                .ToList();
            EditorUtility.SetDirty(database);
            return database.items.Count;
        }

        public static EcoSortSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EcoSortSettings>(SettingsPath);
            if (settings != null) return settings;
            EnsureFolder(Path.GetDirectoryName(SettingsPath).Replace('\\', '/'));
            settings = ScriptableObject.CreateInstance<EcoSortSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            return settings;
        }

        // ------------------------------------------------------------------ names

        static bool TryCategory(string folderName, out WasteCategory category)
        {
            string f = folderName.ToLowerInvariant();
            if (f.StartsWith("recycl")) { category = WasteCategory.Recycling; return true; }
            if (f.StartsWith("organic") || f.StartsWith("compost")) { category = WasteCategory.Organics; return true; }
            if (f.StartsWith("trash") || f.StartsWith("garbage") || f.StartsWith("landfill")) { category = WasteCategory.Trash; return true; }
            category = WasteCategory.Trash;
            return false;
        }

        static int ExtensionRank(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            int i = Array.IndexOf(ModelExtensions, ext);
            return i < 0 ? 99 : i;
        }

        /// <summary>"PizzaBoxFBX" -> "pizzabox", "food-kit-chopstick" -> "foodkitchopstick".</summary>
        static string Key(string fileName)
        {
            string k = new string(fileName.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
            foreach (string suffix in new[] { "fbx", "obj" })
                if (k.Length > suffix.Length + 2 && k.EndsWith(suffix)) k = k.Substring(0, k.Length - suffix.Length);
            return k;
        }

        static string ItemId(string key)
        {
            return KnownItems.TryGetValue(key, out var known) ? Key(known.name) : key;
        }

        /// <summary>"cooking-knife" -> "Cooking Knife", "EmptyBottle" -> "Empty Bottle", "Tissue1" -> "Tissue".</summary>
        static string PrettyName(string fileName)
        {
            var sb = new StringBuilder();
            char prev = ' ';
            foreach (char c in fileName)
            {
                if (c == '-' || c == '_' || c == ' ' || c == '.') { sb.Append(' '); prev = ' '; continue; }
                if (char.IsDigit(c)) continue;
                if (char.IsUpper(c) && char.IsLower(prev)) sb.Append(' ');
                sb.Append(c);
                prev = c;
            }
            var words = sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.ToLowerInvariant() != "fbx" && w.ToLowerInvariant() != "obj")
                .Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1));
            string result = string.Join(" ", words);
            return string.IsNullOrEmpty(result) ? fileName : result;
        }

        static string Pascal(string displayName)
        {
            return new string(displayName.Where(char.IsLetterOrDigit).ToArray());
        }

        static string Explanation(Known known, WasteCategory category)
        {
            if (known != null && known.category == category) return known.why;
            switch (category)
            {
                case WasteCategory.Recycling:
                    return "Clean paper, cardboard, cartons, metal cans, glass bottles and plastic bottles go loose in the blue recycling cart.";
                case WasteCategory.Organics:
                    return "Food scraps and food-soiled paper go in the green organics cart.";
                default:
                    return "This item cannot be recycled or composted in Minneapolis, so it goes in the garbage cart.";
            }
        }

        static string Truncate(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max) + "...";
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ------------------------------------------------------------------ the 30 project items
        // key = file name in lower case without symbols. colors: "colormap" (Kenney texture),
        // or one entry per material slot: "#RRGGBB" or "keep" (keep the model's own colour).

        class Known
        {
            public string name;
            public WasteCategory category;
            public float size;
            public string colors;
            public string why;
        }

        static Known K(string name, WasteCategory category, float size, string colors, string why)
        {
            return new Known { name = name, category = category, size = size, colors = colors, why = why };
        }

        const WasteCategory R = WasteCategory.Recycling, O = WasteCategory.Organics, T = WasteCategory.Trash;

        static readonly Dictionary<string, Known> KnownItems = new Dictionary<string, Known>
        {
            // Organics (green cart)
            ["banana"] = K("Banana Peel", O, 0.19f, "#F2D23C,keep", "Fruit and vegetable scraps, including peels, go in the green organics cart."),
            ["broccoli"] = K("Broccoli", O, 0.16f, "colormap", "Vegetable scraps and leftovers are food waste, so they go in organics."),
            ["fishbones"] = K("Fish Bones", O, 0.24f, "colormap", "Minneapolis organics accepts all food, including meat, fish and bones."),
            ["chopsticks"] = K("Wooden Chopsticks", O, 0.23f, "#C89B62", "Wooden items such as chopsticks, popsicle sticks and toothpicks go in organics."),
            ["foodkitchopstick"] = K("Wooden Chopsticks", O, 0.23f, "colormap", "Wooden items such as chopsticks, popsicle sticks and toothpicks go in organics."),
            ["hamburger"] = K("Hamburger", O, 0.11f, "#C98A4B", "Any leftover food, including meat and bread, goes in organics."),
            ["lemon"] = K("Lemon", O, 0.08f, "colormap", "Fruit scraps and peels go in the green organics cart."),
            ["pizza"] = K("Leftover Pizza", O, 0.30f, "#F0B44C", "Leftover food goes in organics, even when it is cooked or greasy."),
            ["rottenapple"] = K("Rotten Apple", O, 0.08f, "keep", "Spoiled or moldy food still goes in organics, not in the trash."),
            ["sandwich"] = K("Sandwich", O, 0.14f, "#E3B878,#6FB84A,#E89A9A,#F2CF4A", "Leftover food goes in organics. Unwrap it first: plastic wrap is trash."),
            ["sushi"] = K("Sushi", O, 0.08f, "#F28C6A", "Rice, fish and other leftovers are food scraps for the organics cart."),
            ["pizzabox"] = K("Pizza Box", O, 0.36f, "#C9A06B", "Pizza boxes from delivery are food-soiled paper, so Minneapolis takes them in organics, not recycling."),
            ["tissue1"] = K("Used Tissue", O, 0.12f, "#F7F7F7", "Tissues, napkins and paper towels go in organics. The recycling cart does not accept them."),

            // Recycling (blue cart)
            ["bottle1"] = K("Glass Bottle", R, 0.25f, "keep", "Glass bottles and jars are recyclable. Empty and rinse them first."),
            ["cannedfood"] = K("Food Can", R, 0.11f, "#C0C4CA,#D9583A,#C0C4CA", "Metal food cans are recyclable. Empty and rinse them first."),
            ["cannedtuna"] = K("Tuna Can", R, 0.085f, "#B9BEC6", "Metal cans, even small ones like tuna cans, are recyclable. Rinse out leftover food."),
            ["crushedbottle"] = K("Crushed Plastic Bottle", R, 0.20f, "#A9D3F0,keep", "Plastic bottles are recyclable. Empty them and put them in the cart loose, not in a bag."),
            ["emptybottle"] = K("Empty Plastic Bottle", R, 0.24f, "#9FD0F5", "Plastic bottles are recyclable. Empty them and put them in the cart loose, not in a bag."),
            ["envolope"] = K("Envelope", R, 0.24f, "#EDE2C8,#D8C9A6", "Mail and paper envelopes are recyclable paper."),
            ["envelope"] = K("Envelope", R, 0.24f, "#EDE2C8,#D8C9A6", "Mail and paper envelopes are recyclable paper."),
            ["milkbox"] = K("Milk Carton", R, 0.22f, "#F2F5FA", "Milk and juice cartons are recyclable in Minneapolis, even though they are not plain paper."),
            ["paper"] = K("Paper", R, 0.28f, "#F7F7F2", "Clean office, school and mail paper is recyclable."),
            ["sodacan"] = K("Soda Can", R, 0.123f, "colormap", "Aluminum cans are recyclable and can become new cans again and again."),
            ["stripedbox"] = K("Cardboard Box", R, 0.30f, "keep", "Clean cardboard is recyclable. Flatten boxes before putting them in the cart."),

            // Trash (garbage cart)
            ["coffeecup"] = K("Paper Coffee Cup", T, 0.13f, "#EFE9DF", "Paper coffee cups are lined with plastic, so they are not recyclable. Only certified compostable cups go in organics."),
            ["cookingknife"] = K("Kitchen Knife", T, 0.26f, "colormap", "Knives and silverware are not accepted in the recycling cart. Donate usable ones."),
            ["cookingspoon"] = K("Cooking Spoon", T, 0.28f, "colormap", "Kitchen utensils are not accepted in the recycling or organics carts. Donate usable ones."),
            ["cup"] = K("Ceramic Mug", T, 0.12f, "colormap", "Ceramics and drinking glasses are not recyclable, so they go in the trash."),
            ["eggcarton"] = K("Foam Egg Carton", T, 0.30f, "#F4F4F7", "Foam (Styrofoam) egg cartons are trash. Paper egg cartons can go in organics."),
            ["pan"] = K("Frying Pan", T, 0.42f, "colormap", "Pots and pans are not accepted in the recycling cart. Donate them or take them to a scrap-metal drop-off."),
            ["platebroken"] = K("Broken Plate", T, 0.26f, "colormap", "Broken dishes and ceramics go in the trash. Wrap sharp pieces first."),
            ["steamer"] = K("Steamer Basket", T, 0.26f, "colormap", "Kitchenware is not accepted in the recycling or organics carts. Donate it if it still works."),
        };
    }
}
