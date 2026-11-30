using UnityEngine;

namespace EcoSort
{
    /// <summary>A gate on the floor. When the player's head enters it, the target scene loads.</summary>
    public class ScenePortal : MonoBehaviour
    {
        public string targetScene;

        [Tooltip("Horizontal distance (metres) from the gate centre that triggers the change.")]
        public float radius = 0.7f;

        [Tooltip("Ignore the gate for this many seconds after the scene starts.")]
        public float armDelay = 2f;

        float armedAt;

        void Start()
        {
            armedAt = Time.time + armDelay;
        }

        void Update()
        {
            if (Time.time < armedAt) return;

            var cam = Camera.main;
            if (cam == null) return;

            Vector3 offset = cam.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude < radius * radius)
            {
                armedAt = float.MaxValue; // trigger only once
                SceneLoader.Load(targetScene);
            }
        }
    }
}
