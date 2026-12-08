using System.Collections.Generic;
using UnityEngine;

namespace EcoSort
{
    public sealed class GalleryZoneLighting : MonoBehaviour
    {
        [SerializeField] Transform exhibits;
        [SerializeField] Transform lighting;

        static readonly int Glow = Shader.PropertyToID("_Glow");

        sealed class Zone
        {
            public Bounds Bounds;
            public float Brightness = -1f;
            public readonly MaterialPropertyBlock Properties = new MaterialPropertyBlock();
            public readonly List<Renderer> Halos = new List<Renderer>();
            public readonly List<Renderer> Diffusers = new List<Renderer>();
            public readonly List<(Light lamp, float intensity)> Lamps = new List<(Light, float)>();

            public bool Contains(Vector3 point)
            {
                return point.x >= Bounds.min.x && point.x <= Bounds.max.x
                    && point.z >= Bounds.min.z && point.z <= Bounds.max.z;
            }

            public void Apply(float amount)
            {
                Brightness = amount;
                Properties.SetColor(Glow, new Color(1f, 1f, 1f, .30f * amount));
                foreach (Renderer halo in Halos)
                {
                    halo.enabled = amount > 0f;
                    halo.SetPropertyBlock(Properties);
                }

                Properties.SetColor(Glow, new Color(1f, 1f, 1f, .98f * amount));
                foreach (Renderer diffuser in Diffusers)
                {
                    diffuser.enabled = amount > 0f;
                    diffuser.SetPropertyBlock(Properties);
                }

                foreach (var entry in Lamps)
                    entry.lamp.intensity = entry.intensity * Mathf.Lerp(.30f, 1.05f, amount);
            }
        }

        readonly List<Zone> zones = new List<Zone>(3);
        Camera playerCamera;
        Material floorGlow;
        Material cabinetGlow;

        void Start()
        {
            Shader shader = Resources.Load<Shader>("EcoSort/GalleryZoneGlow");
            if (shader != null && shader.isSupported)
            {
                floorGlow = new Material(shader) { name = "Soft white cabinet halo", renderQueue = 2970 };
                floorGlow.SetFloat("_Radial", 1f);
                cabinetGlow = new Material(shader) { name = "Warm cabinet diffuser", renderQueue = 2980 };
            }
            else
            {
                Debug.LogWarning("EcoSort gallery zone glow shader is missing or unsupported.", this);
            }

            AddZone("Zone_Recycling");
            AddZone("Zone_Organics");
            AddZone("Zone_Trash");

            foreach (Light lamp in lighting.GetComponentsInChildren<Light>())
            {
                Zone zone = lamp.type == LightType.Spot
                    ? zones.Find(candidate => candidate.Contains(lamp.transform.position))
                    : null;
                if (zone != null)
                    zone.Lamps.Add((lamp, lamp.intensity));
                else
                    lamp.intensity *= .48f;
            }

            playerCamera = Camera.main;
            foreach (Zone zone in zones)
                zone.Apply(playerCamera != null && zone.Contains(playerCamera.transform.position) ? 1f : 0f);
        }

        void AddZone(string name)
        {
            Transform root = exhibits.Find(name);
            if (root == null) return;
            Transform area = root.Find("FloorArea");
            if (area == null || !area.TryGetComponent(out Renderer floor)) return;

            var zone = new Zone { Bounds = floor.bounds };
            zones.Add(zone);
            floor.enabled = false;
            if (floorGlow == null) return;

            foreach (Transform stand in root)
            {
                Transform pedestal = stand.Find("Pedestal");
                if (pedestal == null || !pedestal.TryGetComponent(out Renderer caseRenderer)) continue;
                Bounds bounds = caseRenderer.bounds;
                var diffuser = GameObject.CreatePrimitive(PrimitiveType.Cube);
                diffuser.name = "Internal cabinet diffuser";
                diffuser.transform.SetParent(stand, false);
                diffuser.transform.position = new Vector3(bounds.center.x, bounds.max.y - .135f, bounds.center.z);
                diffuser.transform.localScale = new Vector3(bounds.size.x * .79f, .055f, bounds.size.z * .79f);
                diffuser.GetComponent<Collider>().enabled = false;

                Renderer renderer = diffuser.GetComponent<Renderer>();
                renderer.sharedMaterial = cabinetGlow;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
                zone.Diffusers.Add(renderer);

                var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                halo.name = "Soft white light beneath cabinet";
                halo.transform.SetParent(stand, false);
                halo.transform.SetPositionAndRotation(
                    new Vector3(bounds.center.x, area.position.y + .004f, bounds.center.z),
                    Quaternion.Euler(90f, 0f, 0f));
                halo.transform.localScale = new Vector3(bounds.size.x * 2.1f, bounds.size.z * 2.1f, 1f);
                halo.GetComponent<Collider>().enabled = false;
                Renderer haloRenderer = halo.GetComponent<Renderer>();
                haloRenderer.sharedMaterial = floorGlow;
                haloRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                haloRenderer.receiveShadows = false;
                haloRenderer.enabled = false;
                zone.Halos.Add(haloRenderer);
            }
        }

        void Update()
        {
            if (playerCamera == null) playerCamera = Camera.main;
            if (playerCamera == null) return;

            Vector3 position = playerCamera.transform.position;
            foreach (Zone zone in zones)
            {
                float target = zone.Contains(position) ? 1f : 0f;
                float next = Mathf.MoveTowards(zone.Brightness, target, Time.deltaTime * 2.8f);
                if (next != zone.Brightness) zone.Apply(next);
            }
        }

        void OnDestroy()
        {
            if (floorGlow != null) Destroy(floorGlow);
            if (cabinetGlow != null) Destroy(cabinetGlow);
        }
    }
}
