using UnityEngine;

namespace EcoSort
{
    /// <summary>
    /// Testing shortcut: press 1 / 2 / 3 on the keyboard to jump to a stage.
    /// Optionally turns off the XR rig's jump (XRI Starter Assets). Off by default: quick sort only uses A.
    /// </summary>
    public class SceneHotkeys : MonoBehaviour
    {
        [Tooltip("Turn off the XR rig's Jump (not needed: quick sort only uses the A button).")]
        public bool disableJump = false;

        void Start()
        {
            if (!disableJump) return;
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>())
            {
                if (behaviour != null && behaviour.GetType().Name == "JumpProvider")
                {
                    behaviour.enabled = false;
                    Debug.Log("[EcoSort] Jump turned off (its button is used for quick sort).");
                }
            }
        }

        void Update()
        {
            for (int i = 0; i < SceneLoader.Stages.Length; i++)
            {
                if (WasPressed(i + 1))
                {
                    SceneLoader.Load(SceneLoader.Stages[i]);
                    return;
                }
            }
        }

        static bool WasPressed(int digit)
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return false;
            switch (digit)
            {
                case 1: return keyboard.digit1Key.wasPressedThisFrame;
                case 2: return keyboard.digit2Key.wasPressedThisFrame;
                case 3: return keyboard.digit3Key.wasPressedThisFrame;
                default: return false;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Alpha0 + digit);
#else
            return false;
#endif
        }
    }
}
