using UnityEngine;

namespace EcoSort
{
    /// <summary>
    /// Stage 2 exhibit: spins slowly on its pedestal. The player can grab it to look closer;
    /// after letting go it floats for a moment and then glides back to the pedestal.
    /// </summary>
    public class ExhibitItem : MonoBehaviour
    {
        public float spinDegreesPerSecond = 20f;
        public float returnDelay = 1.5f;
        public float returnDuration = 0.6f;

        Vector3 homePosition;
        Quaternion homeRotation;
        GrabUtil.Handle grab;
        Rigidbody body;

        bool wasHeld;
        float releasedAt = -1f;
        bool returning;
        float returnStart;
        Vector3 fromPosition;
        Quaternion fromRotation;

        void Start()
        {
            homePosition = transform.position;
            homeRotation = transform.rotation;
            grab = GrabUtil.Find(gameObject);
            body = GetComponent<Rigidbody>();
        }

        void Update()
        {
            if (GrabUtil.IsHeld(grab))
            {
                wasHeld = true;
                returning = false;
                releasedAt = -1f;
                return;
            }

            if (wasHeld)
            {
                wasHeld = false;
                releasedAt = Time.time;
                StopMotion();
            }

            if (releasedAt >= 0f && !returning && Time.time - releasedAt >= returnDelay)
            {
                returning = true;
                returnStart = Time.time;
                fromPosition = transform.position;
                fromRotation = transform.rotation;
            }

            if (returning)
            {
                float t = Mathf.Clamp01((Time.time - returnStart) / returnDuration);
                float smooth = t * t * (3f - 2f * t);
                transform.SetPositionAndRotation(
                    Vector3.Lerp(fromPosition, homePosition, smooth),
                    Quaternion.Slerp(fromRotation, homeRotation, smooth));
                if (t >= 1f)
                {
                    returning = false;
                    releasedAt = -1f;
                }
                return;
            }

            if (releasedAt < 0f)
            {
                // Resting on the pedestal: slow spin.
                homeRotation = Quaternion.Euler(0f, spinDegreesPerSecond * Time.deltaTime, 0f) * homeRotation;
                transform.SetPositionAndRotation(homePosition, homeRotation);
            }
        }

        void StopMotion()
        {
            if (body == null) return;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = true;
            body.useGravity = false;
        }
    }
}
