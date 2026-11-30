using UnityEngine;

namespace EcoSort
{
    /// <summary>Slowly spins an exhibit on its pedestal (Stage 2).</summary>
    public class SlowRotate : MonoBehaviour
    {
        public float degreesPerSecond = 20f;

        void Update()
        {
            transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
