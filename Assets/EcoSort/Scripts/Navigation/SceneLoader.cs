using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSort
{
    public static class SceneLoader
    {
        public const string Stage1 = "01_Classroom";
        public const string Stage2 = "02_Gallery";
        public const string Stage3 = "03_Challenge";

        public static readonly string[] Stages = { Stage1, Stage2, Stage3 };

        public static void Load(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                SceneManager.LoadScene(sceneName);
            else
                Debug.LogWarning($"[EcoSort] Scene '{sceneName}' is not in the build scene list. " +
                                 "Run EcoSort > Build All Stage Scenes, or add it in File > Build Profiles.");
        }
    }
}
