using UnityEngine;

namespace EcoSort
{
    /// <summary>
    /// One waste item (e.g. "Plastic Water Bottle"). Shared by all three stages:
    /// Stage 2 shows it on a pedestal, the quiz asks about it, Stage 3 lets the player sort it.
    /// </summary>
    [CreateAssetMenu(menuName = "EcoSort/Waste Item", fileName = "NewWasteItem")]
    public class WasteItemData : ScriptableObject
    {
        [Tooltip("Unique, lowercase, no spaces. Used by the scene builder.")]
        public string itemId;

        public string displayName;
        public WasteCategory category;
        public Difficulty difficulty;

        [TextArea(2, 5)]
        [Tooltip("One or two sentences explaining WHY the item belongs in this cart (based on minneapolismn.gov).")]
        public string explanation;

        [Header("Model")]
        [Tooltip("Drag a model prefab here (e.g. from Rojatzo's Garbage Assets). Leave empty to use the placeholder.")]
        public GameObject modelPrefab;

        [Header("Placeholder (used until a model is assigned)")]
        public PlaceholderShape placeholderShape = PlaceholderShape.Box;

        [Tooltip("Real-world size in metres (x = width, y = height, z = depth). Models are scaled to fit this size.")]
        public Vector3 size = new Vector3(0.1f, 0.1f, 0.1f);

        public Color placeholderColor = Color.white;
    }
}
