using UnityEngine;

namespace EcoSort
{
    /// <summary>
    /// Project-wide options for the scene builder (Assets/EcoSort/Data/EcoSortSettings.asset).
    /// Drag bin models here (e.g. from "Plastic Trash Bins"), then run EcoSort > Build All Stage Scenes.
    /// </summary>
    [CreateAssetMenu(menuName = "EcoSort/Settings", fileName = "EcoSortSettings")]
    public class EcoSortSettings : ScriptableObject
    {
        [Header("Bin models (optional; leave empty to use the simple box bins)")]
        public GameObject recyclingBinModel;
        public GameObject organicsBinModel;
        public GameObject trashBinModel;

        [Tooltip("Recolour the bin models blue / green / dark grey.")]
        public bool tintBinModels = false;

        [Tooltip("Size of every bin in metres (width, height, depth). Models are scaled to fit.")]
        public Vector3 binSize = new Vector3(0.6f, 0.8f, 0.6f);

        [Tooltip("Size of the three working bins in Stage 3 (metres). Wider openings make large items such as pizza easier to sort.")]
        public Vector3 challengeBinSize = new Vector3(1.0f, 0.85f, 0.9f);

        [Header("Stage 3")]
        [Tooltip("How many items are drawn from the database for each round.")]
        public int itemsPerRound = 10;

        public GameObject BinModel(WasteCategory category)
        {
            switch (category)
            {
                case WasteCategory.Recycling: return recyclingBinModel;
                case WasteCategory.Organics: return organicsBinModel;
                default: return trashBinModel;
            }
        }
    }
}
