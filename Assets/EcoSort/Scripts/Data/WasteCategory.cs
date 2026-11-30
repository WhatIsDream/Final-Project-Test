using UnityEngine;

namespace EcoSort
{
    /// <summary>The three Minneapolis carts.</summary>
    public enum WasteCategory
    {
        Recycling,
        Organics,
        Trash
    }

    public enum Difficulty
    {
        Easy,
        Tricky
    }

    /// <summary>Simple shape used until a real 3D model is assigned to an item.</summary>
    public enum PlaceholderShape
    {
        Box,
        Cylinder,
        Sphere,
        Capsule
    }

    public static class WasteCategoryInfo
    {
        public static string Label(WasteCategory category)
        {
            switch (category)
            {
                case WasteCategory.Recycling: return "Recycling";
                case WasteCategory.Organics: return "Organics";
                default: return "Trash";
            }
        }

        public static string CartDescription(WasteCategory category)
        {
            switch (category)
            {
                case WasteCategory.Recycling: return "Blue cart";
                case WasteCategory.Organics: return "Green cart (compost)";
                default: return "Garbage cart";
            }
        }

        /// <summary>Colour used for bins, floor zones and signs.</summary>
        public static Color Tint(WasteCategory category)
        {
            switch (category)
            {
                case WasteCategory.Recycling: return new Color(0.12f, 0.39f, 0.78f);
                case WasteCategory.Organics: return new Color(0.18f, 0.62f, 0.31f);
                default: return new Color(0.28f, 0.28f, 0.30f);
            }
        }
    }
}
