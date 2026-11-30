using UnityEngine;

namespace EcoSort
{
    /// <summary>Gives a world-space canvas the headset camera, so mouse clicks in the Game view also work.</summary>
    [RequireComponent(typeof(Canvas))]
    public class WorldCanvasCamera : MonoBehaviour
    {
        void Start()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas.worldCamera == null) canvas.worldCamera = Camera.main;
        }
    }
}
