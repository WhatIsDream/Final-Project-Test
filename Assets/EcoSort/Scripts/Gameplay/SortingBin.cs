using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EcoSort
{
    /// <summary>
    /// Trigger volume inside a bin. When a WasteItem has been released inside it for a short moment,
    /// the bin checks the category, shows feedback (text, flashing rim, sound) and reports the result.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SortingBin : MonoBehaviour
    {
        public WasteCategory category;
        public TMP_Text feedbackText;
        public FeedbackLight rimLight;
        public AudioSource audioSource;

        [Tooltip("On: every item counts once (right or wrong, it disappears). Off: wrong items go back to where they started.")]
        public bool oneAttempt = true;

        [Tooltip("Seconds an item must rest inside the bin (not held) before it counts.")]
        public float settleTime = 0.35f;
        public float feedbackDuration = 4f;

        /// <summary>Every active bin (used by the quick-sort aiming).</summary>
        public static readonly List<SortingBin> All = new List<SortingBin>();

        /// <summary>The whole bin (walls, label, model): the parent of this trigger.</summary>
        public Transform BinRoot => transform.parent != null ? transform.parent : transform;

        /// <summary>A point in the upper part of the bin's opening; items dropped here fall in.</summary>
        public Vector3 DropPoint
        {
            get
            {
                var bounds = GetComponent<Collider>().bounds;
                return bounds.center + Vector3.up * bounds.extents.y * 0.5f;
            }
        }

        readonly Dictionary<WasteItem, float> itemsInside = new Dictionary<WasteItem, float>();
        readonly Dictionary<WasteItem, GrabUtil.Handle> grabHandles = new Dictionary<WasteItem, GrabUtil.Handle>();

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
        }

        void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            var item = other.GetComponentInParent<WasteItem>();
            if (item != null && !item.IsSorted && !itemsInside.ContainsKey(item))
                itemsInside[item] = 0f;
        }

        void OnTriggerExit(Collider other)
        {
            var item = other.GetComponentInParent<WasteItem>();
            if (item != null) itemsInside.Remove(item);
        }

        void Update()
        {
            if (itemsInside.Count == 0) return;

            foreach (var item in new List<WasteItem>(itemsInside.Keys))
            {
                if (item == null || !item.gameObject.activeInHierarchy || item.IsSorted)
                {
                    itemsInside.Remove(item);
                    continue;
                }

                // Only count an item after the player lets go of it.
                if (IsHeld(item))
                {
                    itemsInside[item] = 0f;
                    continue;
                }

                itemsInside[item] += Time.deltaTime;
                if (itemsInside[item] >= settleTime)
                {
                    itemsInside.Remove(item);
                    Resolve(item);
                }
            }
        }

        bool IsHeld(WasteItem item)
        {
            if (!grabHandles.TryGetValue(item, out var handle))
            {
                handle = GrabUtil.Find(item.gameObject);
                grabHandles[item] = handle;
            }
            if (handle != null) return GrabUtil.IsHeld(handle);

            var body = item.GetComponent<Rigidbody>();
            return body != null && body.isKinematic;
        }

        void Resolve(WasteItem item)
        {
            bool correct = item.data != null && item.data.category == category;

            if (correct)
            {
                ShowFeedback($"Correct!\n<size=70%>{item.DisplayName} goes in {WasteCategoryInfo.Label(category)}.</size>",
                    new Color(0.3f, 1f, 0.4f));
                item.MarkSorted();
            }
            else
            {
                string answer = item.data != null ? WasteCategoryInfo.Label(item.data.category) : "another bin";
                string why = item.data != null ? item.data.explanation : "";
                ShowFeedback($"Wrong!\n<size=70%>{item.DisplayName} goes in {answer}.\n{why}</size>",
                    new Color(1f, 0.45f, 0.4f));
                if (oneAttempt) item.MarkSorted();
                else StartCoroutine(ReturnToStart(item));
            }

            if (rimLight != null) rimLight.Flash(correct);
            FeedbackSounds.Play(audioSource, correct ? FeedbackSounds.Correct : FeedbackSounds.Wrong);

            SortingSession.ReportItem(item, category, correct);
        }

        IEnumerator ReturnToStart(WasteItem item)
        {
            yield return new WaitForSeconds(1f);
            if (item != null) item.ResetToStart();
        }

        void ShowFeedback(string message, Color color)
        {
            if (feedbackText == null) return;
            feedbackText.text = message;
            feedbackText.color = color;
            CancelInvoke(nameof(ClearFeedback));
            Invoke(nameof(ClearFeedback), feedbackDuration);
        }

        void ClearFeedback()
        {
            if (feedbackText != null) feedbackText.text = "";
        }
    }
}
