using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace EcoSort
{
    // Builds the opening exhibit on top of the existing Stage 1 floor and XR rig.
    public sealed class RiversideIntro : MonoBehaviour
    {
        [SerializeField] GameObject floor;
        [SerializeField] Transform galleryGate;
        [SerializeField] Material surfaceMaterial;
        static readonly Color Cream = new Color32(251, 244, 217, 255);

        [SerializeField] Texture2D timberColor;
        [SerializeField] Texture2D timberNormal;
        [SerializeField] Texture2D timberSmoothness;
        [SerializeField] Texture2D panorama;
        [SerializeField] Shader panoramaShader;
        Material timber;
        Material previousSky;
        Material photoSky;
        static readonly int BaseMapOffset = Shader.PropertyToID("_BaseMap_ST");

#if UNITY_EDITOR
        const string SceneryPath = "Assets/EcoSort/Scripts/Riverside/Scenery/";

        [ContextMenu("Reconnect Riverside Scenery")]
        void ReconnectScenery()
        {
            UnityEditor.Undo.RecordObject(this, "Reconnect Riverside Scenery");
            ResolveScenery();
            UnityEditor.EditorUtility.SetDirty(this);
            if (gameObject.scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        void ResolveScenery()
        {
            if (panorama == null) panorama = LoadScenery<Texture2D>("SpreeBankPanorama.jpg");
            if (panoramaShader == null) panoramaShader = LoadScenery<Shader>("RiversidePanoramic.shader");
        }

        static T LoadScenery<T>(string filename) where T : Object
        {
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(SceneryPath + filename);
        }
#endif

        void Awake()
        {
            var board = galleryGate.parent.Find("BlackboardBoard")?.GetComponent<PagedBoard>();
            if (board == null) return;
            for (int i = 0; i < board.pages.Count; i++)
                board.pages[i] = board.pages[i].Replace("green gate", "wooden entrance");

            if (board.pageText != null)
            {
                board.pageText.rectTransform.sizeDelta = new Vector2(2470, 920);
                board.pageText.rectTransform.anchoredPosition = new Vector2(0, 85);
                board.pageText.margin = new Vector4(10, 10, 10, 0);
                board.pageText.alignment = TextAlignmentOptions.TopLeft;
            }
        }

        void Start()
        {
#if UNITY_EDITOR
            ResolveScenery();
#endif
            timber = MakePbr(timberColor, timberNormal, timberSmoothness, .78f, .68f);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var controller in root.GetComponentsInChildren<ControllerInputActionManager>())
                    controller.smoothTurnEnabled = true;
            }

            BuildPlatform();
            BuildLessonSupports();
            BuildDisplayFrame("Blackboard", 5.2f, 2.3f, .075f);
            BuildDisplayFrame("ScreenFrame", 2.9f, 1.7f, .07f);
        }

        void BuildPlatform()
        {
            galleryGate.position = new Vector3(4.36f, 0f, 4.85f);
            foreach (Transform decoration in galleryGate)
                decoration.gameObject.SetActive(false);

            galleryGate.rotation = Quaternion.Euler(0f, 90f, 0f);
            BuildGalleryEntrance(galleryGate.position, galleryGate.rotation);

            ApplyPbr(floor, timber, new Vector2(4f, 5f));
            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.backgroundColor = new Color32(181, 195, 203, 255);
                camera.farClipPlane = 115f;
            }
            Shader skyShader = panoramaShader != null ? panoramaShader : Shader.Find("EcoSort/Riverside Panoramic");
            if (skyShader != null && skyShader.isSupported && panorama != null)
            {
                previousSky = RenderSettings.skybox;
                photoSky = new Material(skyShader);
                photoSky.SetTexture("_MainTex", panorama);
                RenderSettings.skybox = photoSky;
            }
            else
            {
                Debug.LogWarning("Riverside panorama or shader is unavailable. Using the scene skybox.", this);
            }

            RenderSettings.ambientLight = new Color32(168, 182, 186, 255);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(167, 184, 191, 255);
            RenderSettings.fogStartDistance = 13;
            RenderSettings.fogEndDistance = 65;
            Light sky = new GameObject("Light after rain").AddComponent<Light>();
            sky.transform.SetParent(transform);
            sky.transform.rotation = Quaternion.Euler(35, -38, 0);
            sky.type = LightType.Directional;
            sky.color = new Color32(255, 235, 206, 255);
            sky.intensity = 1.16f;
            sky.shadows = LightShadows.Soft;
            sky.shadowStrength = .68f;

            BuildRailing(new Vector3(-4.85f, 0f, .15f), new Vector3(-4.85f, 0f, 11.85f));
            BuildRailing(new Vector3(4.85f, 0f, .15f), new Vector3(4.85f, 0f, 11.85f));
            BuildRailing(new Vector3(-4.85f, 0f, .15f), new Vector3(4.85f, 0f, .15f));
            BuildRailing(new Vector3(-4.85f, 0f, 11.85f), new Vector3(4.85f, 0f, 11.85f));
        }

        void BuildRailing(Vector3 start, Vector3 end)
        {
            Vector3 midpoint = (start + end) * .5f;
            float length = Vector3.Distance(start, end);
            Quaternion rotation = Quaternion.LookRotation(end - start);
            var barrier = new GameObject("Platform edge collider");
            barrier.transform.SetParent(transform);
            barrier.transform.SetPositionAndRotation(midpoint + Vector3.up * .54f, rotation);
            barrier.AddComponent<BoxCollider>().size = new Vector3(.14f, 1.08f, length + .14f);

            foreach (float height in new[] { .49f, 1.02f })
            {
                var rail = Box("Wooden guardrail", midpoint + Vector3.up * height,
                    new Vector3(.12f, .12f, length + .12f));
                rail.transform.rotation = rotation;
                ApplyPbr(rail, timber, new Vector2(1, length * .65f));
            }

            int sections = Mathf.CeilToInt(length / 1.9f);
            for (int i = 0; i <= sections; i++)
            {
                var post = Box("Guardrail post", Vector3.Lerp(start, end, (float)i / sections) + Vector3.up * .54f,
                    new Vector3(.14f, 1.08f, .14f));
                ApplyPbr(post, timber, Vector2.one);
            }
        }

        void BuildGalleryEntrance(Vector3 entrance, Quaternion rotation)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var post = Box("Gallery entrance post", entrance + rotation * new Vector3(side * .68f, 1.06f, 0),
                    new Vector3(.13f, 2.12f, .15f), true);
                post.transform.rotation = rotation;
                ApplyPbr(post, timber, Vector2.one);
            }
            var header = Box("Gallery entrance sign", entrance + new Vector3(0, 2.16f, 0),
                new Vector3(1.52f, .33f, .12f));
            header.transform.rotation = rotation;
            ApplyPbr(header, timber, new Vector2(1.25f, .5f));
            var label = Label("EXHIBITION HALL", entrance + rotation * new Vector3(0, 2.16f, -.067f),
                new Vector2(1.42f, .25f), 6.8f, Cream);
            label.transform.rotation = rotation;
        }

        void BuildDisplayFrame(string displayName, float width, float height, float trim)
        {
            Transform display = galleryGate.parent.Find(displayName);
            if (display == null) return;

            for (int side = -1; side <= 1; side += 2)
            {
                var upright = Box(displayName + " outer vertical trim",
                    display.position + new Vector3(side * (width + trim) * .5f, 0, 0),
                    new Vector3(trim, height, .09f));
                ApplyPbr(upright, timber, new Vector2(1, 2));

                var horizontal = Box(displayName + " outer horizontal trim",
                    display.position + new Vector3(0, side * (height + trim) * .5f, 0),
                    new Vector3(width + 2 * trim, trim, .09f));
                ApplyPbr(horizontal, timber, new Vector2(3, 1));
            }
        }

        void BuildLessonSupports()
        {
            foreach (float x in new[] { -3.45f, .85f, 2.28f, 4.42f })
            {
                var post = Box("Lesson display post", new Vector3(x, .78f, 11.04f),
                    new Vector3(.14f, 1.56f, .16f));
                ApplyPbr(post, timber, Vector2.one);
            }
        }

        TextMeshPro Label(string content, Vector3 position, Vector2 size, float fontSize, Color color)
        {
            var label = new GameObject("Sign text").AddComponent<TextMeshPro>();
            label.transform.SetParent(transform);
            label.transform.position = position;
            label.rectTransform.sizeDelta = size * 10;
            label.transform.localScale = Vector3.one * .1f;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = fontSize;
            label.color = color;
            label.text = content;
            return label;
        }

        GameObject Box(string name, Vector3 position, Vector3 size, bool solid = false)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(transform);
            box.transform.SetPositionAndRotation(position, Quaternion.identity);
            box.transform.localScale = size;
            box.GetComponent<Collider>().enabled = solid;
            return box;
        }

        Material MakePbr(Texture2D albedo, Texture2D normal, Texture2D smoothness, float brightness, float gloss)
        {
            var material = new Material(surfaceMaterial);
            material.SetTexture("_BaseMap", albedo);
            material.SetColor("_BaseColor", new Color(brightness, brightness, brightness));
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", .82f);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap", smoothness);
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Smoothness", gloss);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            return material;
        }

        static void ApplyPbr(GameObject target, Material material, Vector2 tiling)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            var properties = new MaterialPropertyBlock();
            properties.SetVector(BaseMapOffset, new Vector4(tiling.x, tiling.y, 0, 0));
            renderer.SetPropertyBlock(properties);
        }

        void OnDestroy()
        {
            if (timber != null) Destroy(timber);
            if (photoSky != null)
            {
                if (RenderSettings.skybox == photoSky) RenderSettings.skybox = previousSky;
                Destroy(photoSky);
            }
        }
    }
}
