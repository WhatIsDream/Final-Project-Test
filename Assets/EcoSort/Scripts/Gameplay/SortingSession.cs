using System;

namespace EcoSort
{
    /// <summary>Score for the current Stage 3 run, plus an event that fires every time an item lands in a bin.</summary>
    public static class SortingSession
    {
        public static int Correct { get; private set; }
        public static int Wrong { get; private set; }
        public static int Total { get; private set; }

        public static event Action Changed;

        /// <summary>item, the bin it was put in, whether that was correct.</summary>
        public static event Action<WasteItem, WasteCategory, bool> ItemSorted;

        public static void Begin(int totalItems)
        {
            Correct = 0;
            Wrong = 0;
            Total = totalItems;
            Changed?.Invoke();
        }

        public static void Report(bool correct)
        {
            if (correct) Correct++;
            else Wrong++;
            Changed?.Invoke();
        }

        public static void ReportItem(WasteItem item, WasteCategory binCategory, bool correct)
        {
            Report(correct);
            ItemSorted?.Invoke(item, binCategory, correct);
        }
    }
}
