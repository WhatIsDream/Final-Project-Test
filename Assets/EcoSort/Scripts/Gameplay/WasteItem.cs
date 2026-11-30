using System.Collections;
using UnityEngine;

namespace EcoSort
{
    /// <summary>
    /// Put on every waste object in a scene. Links the object to its data, remembers its "home"
    /// (where it goes back to) and handles disappearing when it has been sorted.
    /// </summary>
    public class WasteItem : MonoBehaviour
    {
        public WasteItemData data;

        public bool IsSorted { get; private set; }

        Vector3 homePosition;
        Quaternion homeRotation;
        bool hasHome;

        Vector3 originalScale;
        bool originalKinematic;
        bool initialised;
        Rigidbody body;

        public string DisplayName => data != null && !string.IsNullOrEmpty(data.displayName) ? data.displayName : name;
        public WasteCategory Category => data != null ? data.category : WasteCategory.Trash;

        void Awake()
        {
            Init();
        }

        void Init()
        {
            if (initialised) return;
            initialised = true;
            body = GetComponent<Rigidbody>();
            originalScale = transform.localScale;
            originalKinematic = body != null && body.isKinematic;
            if (!hasHome) SetHome(transform.position, transform.rotation);
        }

        void Update()
        {
            // Safety net: if an item falls through the world, bring it back.
            if (!IsSorted && transform.position.y < -3f) ResetToStart();
        }

        public void SetHome(Vector3 position, Quaternion rotation)
        {
            homePosition = position;
            homeRotation = rotation;
            hasHome = true;
        }

        /// <summary>Activates the item and puts its bottom on a surface point (used by the Stage 3 round setup).</summary>
        public void PlaceOnSurface(Vector3 bottomCenter, Quaternion rotation)
        {
            Init();
            gameObject.SetActive(true);
            Revive();

            transform.SetPositionAndRotation(bottomCenter, rotation);
            var bounds = RendererBounds();
            transform.position += bottomCenter - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) + Vector3.up * 0.005f;

            SetHome(transform.position, transform.rotation);
            ResetToStart();
        }

        /// <summary>Called when the item has been put in a bin: it shrinks and disappears.</summary>
        public void MarkSorted()
        {
            if (IsSorted) return;
            IsSorted = true;
            if (isActiveAndEnabled) StartCoroutine(ShrinkAway());
            else gameObject.SetActive(false);
        }

        /// <summary>Undo MarkSorted (used when a new round starts).</summary>
        public void Revive()
        {
            Init();
            StopAllCoroutines();
            IsSorted = false;
            transform.localScale = originalScale;
            if (body != null) body.isKinematic = originalKinematic;
        }

        /// <summary>Puts the item back where it started.</summary>
        public void ResetToStart()
        {
            Init();
            StopMotion();
            transform.SetPositionAndRotation(homePosition, homeRotation);
            if (body != null)
            {
                body.position = homePosition;
                body.rotation = homeRotation;
            }
        }

        void StopMotion()
        {
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        IEnumerator ShrinkAway()
        {
            StopMotion();
            if (body != null) body.isKinematic = true;

            const float duration = 0.25f;
            Vector3 start = transform.localScale;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                transform.localScale = start * (1f - t / duration);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        Bounds RendererBounds()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(transform.position, Vector3.one * 0.1f);
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
    }
}
