using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSort
{
    /// <summary>
    /// Stage 3 round logic: draws N random items (all three carts represented) from the pool,
    /// puts them on the table, counts one point per correctly sorted item and shows a results screen.
    /// </summary>
    public class ChallengeGame : MonoBehaviour
    {
        public int itemsPerRound = 10;

        [Tooltip("Every item that can appear (they start inactive).")]
        public List<WasteItem> pool = new List<WasteItem>();

        [Tooltip("Spots on the table where the round's items are placed.")]
        public List<Transform> slots = new List<Transform>();

        [Header("Scoreboard")]
        public GameObject playingView;
        public TMP_Text scoreText;
        public TMP_Text statusText;
        public Button restartButton;

        [Header("Results")]
        public GameObject resultsView;
        public TMP_Text resultsTitle;
        public TMP_Text resultsList;
        public Button playAgainButton;

        [Header("Feedback")]
        public FeedbackLight[] statusLights;
        public AudioSource audioSource;

        readonly List<WasteItem> round = new List<WasteItem>();
        readonly List<string> mistakes = new List<string>();
        int correct;
        int answered;

        void Awake()
        {
            if (restartButton != null) restartButton.onClick.AddListener(NewRound);
            if (playAgainButton != null) playAgainButton.onClick.AddListener(NewRound);
            SortingSession.ItemSorted += OnItemSorted;
        }

        void OnDestroy()
        {
            SortingSession.ItemSorted -= OnItemSorted;
        }

        void Start()
        {
            NewRound();
        }

        void Update()
        {
            // Editor testing: R starts a new round.
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) NewRound();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.R)) NewRound();
#endif
        }

        public void NewRound()
        {
            StopAllCoroutines();
            foreach (var item in pool)
                if (item != null) item.gameObject.SetActive(false);

            round.Clear();
            round.AddRange(PickBalanced(Mathf.Min(itemsPerRound, slots.Count)));
            for (int i = 0; i < round.Count; i++)
                round[i].PlaceOnSurface(slots[i].position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

            correct = 0;
            answered = 0;
            mistakes.Clear();
            SortingSession.Begin(round.Count);

            if (playingView != null) playingView.SetActive(true);
            if (resultsView != null) resultsView.SetActive(false);
            var sorter = GetComponent<QuickSorter>();
            string key = sorter != null ? sorter.Label : "B";
            SetStatus($"Grab an item and drop it in a bin - or point at it and press {key}, then point at a bin and press {key}.", Color.white);
            RefreshScore();
        }

        /// <summary>Random items with every cart represented as evenly as the pool allows.</summary>
        List<WasteItem> PickBalanced(int count)
        {
            var available = pool.Where(p => p != null && p.data != null).ToList();
            var groups = available.GroupBy(p => p.data.category)
                .ToDictionary(g => g.Key, g => g.OrderBy(_ => Random.value).ToList());

            var picked = new List<WasteItem>();
            int perCart = groups.Count > 0 ? count / groups.Count : 0;
            foreach (var group in groups.Values)
                picked.AddRange(group.Take(perCart));

            var rest = available.Except(picked).OrderBy(_ => Random.value);
            picked.AddRange(rest.Take(count - picked.Count));
            return picked.OrderBy(_ => Random.value).ToList();
        }

        void OnItemSorted(WasteItem item, WasteCategory binCategory, bool wasCorrect)
        {
            if (!round.Contains(item)) return;

            answered++;
            if (wasCorrect)
            {
                correct++;
                SetStatus($"Correct! {item.DisplayName} goes in {WasteCategoryInfo.Label(item.Category)}.", new Color(0.4f, 1f, 0.5f));
            }
            else
            {
                mistakes.Add($"<b>{item.DisplayName}</b>: you chose {WasteCategoryInfo.Label(binCategory)}, " +
                             $"correct is <b>{WasteCategoryInfo.Label(item.Category)}</b>");
                SetStatus($"Wrong! {item.DisplayName} goes in {WasteCategoryInfo.Label(item.Category)}.", new Color(1f, 0.5f, 0.45f));
            }

            if (statusLights != null)
                foreach (var lamp in statusLights)
                    if (lamp != null) lamp.Flash(wasCorrect);

            RefreshScore();
            if (answered >= round.Count) StartCoroutine(ShowResultsSoon());
        }

        IEnumerator ShowResultsSoon()
        {
            yield return new WaitForSeconds(1.5f);
            ShowResults();
        }

        void ShowResults()
        {
            if (playingView != null) playingView.SetActive(false);
            if (resultsView != null) resultsView.SetActive(true);

            if (resultsTitle != null) resultsTitle.text = $"Your score: {correct} / {round.Count}";
            if (resultsList != null)
            {
                var sb = new StringBuilder();
                if (mistakes.Count == 0)
                {
                    sb.Append("<color=#7CFF8C>Perfect! Every item went in the right cart.</color>");
                }
                else
                {
                    sb.Append("<color=#FFB0A8>Items to review:</color>\n");
                    foreach (var line in mistakes) sb.Append("• ").Append(line).Append('\n');
                }
                resultsList.text = sb.ToString();
            }

            FeedbackSounds.Play(audioSource, FeedbackSounds.Fanfare);
        }

        void RefreshScore()
        {
            if (scoreText != null)
                scoreText.text = $"Score: {correct} / {round.Count}\n<size=55%>Items left: {round.Count - answered}</size>";
        }

        public void SetStatus(string message, Color color)
        {
            if (statusText == null) return;
            statusText.text = message;
            statusText.color = color;
        }
    }
}
