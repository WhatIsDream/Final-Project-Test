using UnityEngine;

namespace EcoSort
{
    /// <summary>A lamp (and optional real light) that flashes green or red for a moment.</summary>
    public class FeedbackLight : MonoBehaviour
    {
        public Renderer[] renderers;
        public Light pointLight;
        public Color idleColor = new Color(0.22f, 0.22f, 0.25f);
        public float flashDuration = 1.2f;

        public static readonly Color Green = new Color(0.2f, 1f, 0.35f);
        public static readonly Color Red = new Color(1f, 0.2f, 0.15f);

        Material[] materials;
        Color flashColor;
        float flashUntil = -1f;
        bool lit;

        void Awake()
        {
            materials = new Material[renderers != null ? renderers.Length : 0];
            for (int i = 0; i < materials.Length; i++)
            {
                if (renderers[i] == null) continue;
                materials[i] = renderers[i].material; // per-object copy, so other lamps are not affected
                materials[i].EnableKeyword("_EMISSION");
            }
            Apply(idleColor, 0f);
            if (pointLight != null) pointLight.enabled = false;
        }

        public void Flash(bool correct)
        {
            Flash(correct ? Green : Red);
        }

        public void Flash(Color color)
        {
            flashColor = color;
            flashUntil = Time.time + flashDuration;
        }

        void Update()
        {
            if (Time.time < flashUntil)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 18f);
                Apply(flashColor, 3f * pulse);
                if (pointLight != null)
                {
                    pointLight.enabled = true;
                    pointLight.color = flashColor;
                    pointLight.intensity = 3f * pulse;
                }
                lit = true;
            }
            else if (lit)
            {
                Apply(idleColor, 0f);
                if (pointLight != null) pointLight.enabled = false;
                lit = false;
            }
        }

        void Apply(Color color, float emission)
        {
            if (materials == null) return;
            foreach (var m in materials)
            {
                if (m == null) continue;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                else m.color = color;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * emission);
            }
        }
    }
}
