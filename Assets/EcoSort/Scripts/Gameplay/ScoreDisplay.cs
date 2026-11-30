using System.Linq;
using TMPro;
using UnityEngine;

namespace EcoSort
{
    /// <summary>Shows the Stage 3 score on a sign.</summary>
    public class ScoreDisplay : MonoBehaviour
    {
        public TMP_Text text;

        void Start()
        {
            // Only grabbable items (with a Rigidbody) count towards the total.
            int total = FindObjectsByType<WasteItem>()
                .Count(w => w.GetComponent<Rigidbody>() != null);
            SortingSession.Changed += Refresh;
            SortingSession.Begin(total);
        }

        void OnDestroy()
        {
            SortingSession.Changed -= Refresh;
        }

        void Refresh()
        {
            if (text == null) return;
            string result = $"Score: {SortingSession.Correct} / {SortingSession.Total}\n" +
                            $"<size=60%>Mistakes: {SortingSession.Wrong}</size>";
            if (SortingSession.Total > 0 && SortingSession.Correct == SortingSession.Total)
                result += "\n<size=60%>All sorted, great job!</size>";
            text.text = result;
        }
    }
}
