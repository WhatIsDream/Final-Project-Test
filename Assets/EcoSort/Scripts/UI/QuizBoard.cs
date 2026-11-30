using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSort
{
    [Serializable]
    public class QuizQuestion
    {
        [TextArea(2, 4)] public string question;
        public string[] options = new string[3];
        [Tooltip("0 = A, 1 = B, 2 = C")]
        public int correctIndex;
        [TextArea(2, 5)] public string explanation;
    }

    /// <summary>
    /// Stage 2 quiz board: home page -> questions (A/B/C buttons, explanation after each answer) -> results.
    /// Questions can be edited in the Inspector.
    /// </summary>
    public class QuizBoard : MonoBehaviour
    {
        public List<QuizQuestion> questions = new List<QuizQuestion>();

        [Header("Pages")]
        public GameObject homePage;
        public GameObject questionPage;
        public GameObject resultsPage;

        [Header("Home")]
        public Button startButton;

        [Header("Question")]
        public TMP_Text progressText;
        public TMP_Text questionText;
        public TMP_Text explanationText;
        public Button[] optionButtons;
        public TMP_Text[] optionLabels;
        public Button nextButton;
        public TMP_Text nextLabel;

        [Header("Results")]
        public TMP_Text resultsScore;
        public TMP_Text resultsDetail;
        public Button retryButton;
        public Button homeButton;

        [Header("Feedback")]
        public AudioSource audioSource;
        public FeedbackLight lamp;

        public Color optionColor = new Color(0.93f, 0.94f, 0.96f);
        public Color correctColor = new Color(0.45f, 0.85f, 0.5f);
        public Color wrongColor = new Color(0.95f, 0.5f, 0.45f);
        public Color dimColor = new Color(0.7f, 0.72f, 0.75f);

        static readonly string[] Letters = { "A", "B", "C", "D" };

        int index;
        int score;
        bool answered;
        readonly List<string> missed = new List<string>();

        void Awake()
        {
            if (startButton != null) startButton.onClick.AddListener(StartQuiz);
            if (nextButton != null) nextButton.onClick.AddListener(Next);
            if (retryButton != null) retryButton.onClick.AddListener(StartQuiz);
            if (homeButton != null) homeButton.onClick.AddListener(ShowHome);
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int choice = i; // copy for the lambda
                if (optionButtons[i] != null) optionButtons[i].onClick.AddListener(() => Answer(choice));
            }
        }

        void Start()
        {
            ShowHome();
        }

        public void ShowHome()
        {
            SetPage(homePage);
            Click();
        }

        public void StartQuiz()
        {
            index = 0;
            score = 0;
            missed.Clear();
            Click();
            ShowQuestion();
        }

        void ShowQuestion()
        {
            SetPage(questionPage);
            answered = false;
            var q = questions[index];

            progressText.text = $"Question {index + 1} / {questions.Count}";
            questionText.text = q.question;
            explanationText.text = "<color=#9AA3AD>Choose A, B or C below.</color>";

            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool used = i < q.options.Length && !string.IsNullOrEmpty(q.options[i]);
                optionButtons[i].gameObject.SetActive(used);
                if (!used) continue;
                optionButtons[i].interactable = true;
                optionButtons[i].image.color = optionColor;
                optionLabels[i].text = $"<b>{Letters[i]}</b>   {q.options[i]}";
            }
            nextButton.gameObject.SetActive(false);
        }

        void Answer(int choice)
        {
            if (answered) return;
            answered = true;

            var q = questions[index];
            bool correct = choice == q.correctIndex;
            if (correct) score++;
            else missed.Add($"Q{index + 1}: {Shorten(q.question)}  Answer: <b>{Letters[q.correctIndex]}. {q.options[q.correctIndex]}</b>");

            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (!optionButtons[i].gameObject.activeSelf) continue;
                optionButtons[i].interactable = false;
                if (i == q.correctIndex) optionButtons[i].image.color = correctColor;
                else if (i == choice) optionButtons[i].image.color = wrongColor;
                else optionButtons[i].image.color = dimColor;
            }

            string verdict = correct
                ? "<color=#6EE07F><b>Correct!</b></color>  "
                : $"<color=#FF7A6E><b>Not quite.</b></color>  The answer is <b>{Letters[q.correctIndex]}. {q.options[q.correctIndex]}</b>.  ";
            explanationText.text = verdict + q.explanation;

            nextButton.gameObject.SetActive(true);
            nextLabel.text = index + 1 < questions.Count ? "Next  >" : "See results";

            if (lamp != null) lamp.Flash(correct);
            FeedbackSounds.Play(audioSource, correct ? FeedbackSounds.Correct : FeedbackSounds.Wrong);
        }

        void Next()
        {
            Click();
            index++;
            if (index < questions.Count) ShowQuestion();
            else ShowResults();
        }

        void ShowResults()
        {
            SetPage(resultsPage);
            resultsScore.text = $"You got {score} / {questions.Count}";

            var sb = new StringBuilder();
            if (score == questions.Count) sb.Append("Perfect score! You are ready for the Sorting Challenge.");
            else if (score >= questions.Count * 0.7f) sb.Append("Great job! Review these before the challenge:\n");
            else sb.Append("Keep practising! Visit the exhibits again, then try once more.\n");

            foreach (var line in missed) sb.Append("\n• ").Append(line);
            resultsDetail.text = sb.ToString();

            FeedbackSounds.Play(audioSource, FeedbackSounds.Fanfare);
        }

        void SetPage(GameObject page)
        {
            if (homePage != null) homePage.SetActive(page == homePage);
            if (questionPage != null) questionPage.SetActive(page == questionPage);
            if (resultsPage != null) resultsPage.SetActive(page == resultsPage);
        }

        void Click()
        {
            FeedbackSounds.Play(audioSource, FeedbackSounds.Click);
        }

        static string Shorten(string text)
        {
            return text.Length <= 60 ? text : text.Substring(0, 57) + "...";
        }
    }
}
