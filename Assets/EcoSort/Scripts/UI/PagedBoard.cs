using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSort
{
    /// <summary>The Stage 1 blackboard: several pages of text with Previous / Next buttons. Edit the pages in the Inspector.</summary>
    public class PagedBoard : MonoBehaviour
    {
        [TextArea(6, 20)]
        public List<string> pages = new List<string>();

        public TMP_Text pageText;
        public TMP_Text pageNumber;
        public Button previousButton;
        public Button nextButton;
        public AudioSource audioSource;

        int index;

        void Awake()
        {
            if (previousButton != null) previousButton.onClick.AddListener(Previous);
            if (nextButton != null) nextButton.onClick.AddListener(Next);
        }

        void Start()
        {
            Show(0);
        }

        public void Next()
        {
            if (index >= pages.Count - 1) return;
            Show(index + 1);
            FeedbackSounds.Play(audioSource, FeedbackSounds.Click);
        }

        public void Previous()
        {
            if (index <= 0) return;
            Show(index - 1);
            FeedbackSounds.Play(audioSource, FeedbackSounds.Click);
        }

        public void Show(int page)
        {
            if (pages.Count == 0) return;
            index = Mathf.Clamp(page, 0, pages.Count - 1);
            if (pageText != null) pageText.text = pages[index];
            if (pageNumber != null) pageNumber.text = $"{index + 1} / {pages.Count}";
            if (previousButton != null) previousButton.interactable = index > 0;
            if (nextButton != null) nextButton.interactable = index < pages.Count - 1;
        }
    }
}
