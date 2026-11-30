using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EcoSort
{
    /// <summary>The list of all waste items used in the project.</summary>
    [CreateAssetMenu(menuName = "EcoSort/Waste Item Database", fileName = "WasteItemDatabase")]
    public class WasteItemDatabase : ScriptableObject
    {
        public List<WasteItemData> items = new List<WasteItemData>();

        public List<WasteItemData> ByCategory(WasteCategory category)
        {
            return items.Where(i => i != null && i.category == category).ToList();
        }

        public WasteItemData Find(string itemId)
        {
            return items.FirstOrDefault(i => i != null && i.itemId == itemId);
        }
    }
}
