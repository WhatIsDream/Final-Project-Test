using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EcoSort
{
    /// <summary>Controller button used for quick sort (choose one the XR rig does not use, e.g. not the jump button).</summary>
    public enum QuickSortButton { A, B, X, Y, RightTrigger, RightThumbstickClick }

    /// <summary>
    /// Stage 3 "quick sort", so players do not have to carry items around the table:
    ///   1. Point the right controller at an item and press the quick-sort button (default B), or press it while holding an item.
    ///   2. Point at a bin and press it again: the item flies into that bin and is scored as usual.
    ///   Pressing it while pointing at empty space cancels. Change the button in the Inspector ("Button").
    ///   Keyboard for Editor testing: E = the button, Q = cancel (aims with the head).
    /// </summary>
    public class QuickSorter : MonoBehaviour
    {
        public ChallengeGame game;
        [Tooltip("The one button used for quick sort: select, send to bin, and (pressed at empty space) cancel.")]
        public QuickSortButton button = QuickSortButton.B;
        [Tooltip("Optional. Empty = the 'Right Controller' of the XR rig (or the head camera without a headset).")]
        public Transform aimOverride;
        public Material lineMaterial;
        public Material markerMaterial;
        public float maxDistance = 15f;
        public float flightSpeed = 5f;

        static readonly string[] RightHandNames = { "Right Controller", "RightHand Controller", "Right Hand Controller", "RightHand" };

#if ENABLE_INPUT_SYSTEM
        InputAction selectAction;
        InputAction cancelAction;
#endif

        Transform aim;
        LineRenderer line;
        Material lineInstance;
        Transform marker;
        Material markerInstance;

        WasteItem selected;
        WasteItem hovered;
        bool flying;
        readonly Dictionary<WasteItem, GrabUtil.Handle> handles = new Dictionary<WasteItem, GrabUtil.Handle>();

        void Awake()
        {
#if ENABLE_INPUT_SYSTEM
            selectAction = new InputAction("QuickSortSelect", InputActionType.Button);
            selectAction.AddBinding(BindingPath(button));
            selectAction.AddBinding("<Keyboard>/e");
            cancelAction = new InputAction("QuickSortCancel", InputActionType.Button);
            cancelAction.AddBinding("<Keyboard>/q");
#endif
            CreateVisuals();
        }

        void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            selectAction.Enable();
            cancelAction.Enable();
#endif
        }

        void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            selectAction.Disable();
            cancelAction.Disable();
#endif
        }

        void OnDestroy()
        {
#if ENABLE_INPUT_SYSTEM
            selectAction.Dispose();
            cancelAction.Dispose();
#endif
        }

        void Update()
        {
            aim = FindAim();
            if (aim == null) return;

            if (selected != null && (!selected.gameObject.activeInHierarchy || selected.IsSorted)) selected = null;

            var held = FindHeldItem();
            Aim(held, out WasteItem itemHit, out SortingBin binHit, out Vector3 point);
            hovered = selected == null ? itemHit : null;

            if (!flying && SelectPressed())
            {
                var source = selected != null ? selected : held;
                if (source != null && binHit != null)
                {
                    StartCoroutine(SendToBin(source, binHit));
                }
                else if (itemHit != null)
                {
                    Select(itemHit);
                }
                else if (held != null)
                {
                    Select(held);
                }
                else if (selected != null)
                {
                    // A on empty space: cancel
                    selected = null;
                    Hint($"Selection cancelled. Point at an item and press {Label} to select it.", Color.white);
                }
            }

            if (CancelPressed() && selected != null)
            {
                selected = null;
                Hint("Selection cancelled.", Color.white);
            }

            UpdateVisuals(held, point, binHit);
        }

        // ------------------------------------------------------------------ input and aiming

        public static string ButtonLabel(QuickSortButton b)
        {
            switch (b)
            {
                case QuickSortButton.RightTrigger: return "the trigger";
                case QuickSortButton.RightThumbstickClick: return "the right thumbstick (click)";
                default: return b.ToString();
            }
        }

        public string Label => ButtonLabel(button);

        static string BindingPath(QuickSortButton b)
        {
            switch (b)
            {
                case QuickSortButton.A: return "<XRController>{RightHand}/{PrimaryButton}";
                case QuickSortButton.B: return "<XRController>{RightHand}/{SecondaryButton}";
                case QuickSortButton.X: return "<XRController>{LeftHand}/{PrimaryButton}";
                case QuickSortButton.Y: return "<XRController>{LeftHand}/{SecondaryButton}";
                case QuickSortButton.RightTrigger: return "<XRController>{RightHand}/{TriggerButton}";
                default: return "<XRController>{RightHand}/{Primary2DAxisClick}";
            }
        }

        bool SelectPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return selectAction.WasPressedThisFrame();
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.E);
#else
            return false;
#endif
        }

        bool CancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return cancelAction.WasPressedThisFrame();
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Q);
#else
            return false;
#endif
        }

        Transform FindAim()
        {
            if (aimOverride != null) return aimOverride;

            bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
            if (headset)
            {
                if (aim != null && aim != CameraTransform()) return aim;
                foreach (string name in RightHandNames)
                {
                    var go = GameObject.Find(name);
                    if (go != null) return go.transform;
                }
            }
            return CameraTransform();
        }

        static Transform CameraTransform()
        {
            return Camera.main != null ? Camera.main.transform : null;
        }

        void Aim(WasteItem held, out WasteItem itemHit, out SortingBin binHit, out Vector3 point)
        {
            itemHit = null;
            binHit = null;
            point = aim.position + aim.forward * maxDistance;

            var ray = new Ray(aim.position, aim.forward);
            var hits = Physics.SphereCastAll(ray, 0.03f, maxDistance, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            Transform rig = aim.root;

            foreach (var hit in hits)
            {
                var col = hit.collider;
                if (col is CharacterController) continue;
                if (rig != null && col.transform.IsChildOf(rig)) continue;

                var item = col.GetComponentInParent<WasteItem>();
                if (item != null)
                {
                    if (item == held || item == selected || item.IsSorted) continue; // look past the item in hand
                    itemHit = item;
                    point = hit.distance > 0f ? hit.point : ray.GetPoint(0.05f);
                    return;
                }

                foreach (var bin in SortingBin.All)
                {
                    if (bin != null && col.transform.IsChildOf(bin.BinRoot))
                    {
                        binHit = bin;
                        point = hit.distance > 0f ? hit.point : bin.DropPoint;
                        return;
                    }
                }

                if (col.isTrigger) continue; // other triggers do not block the aim
                point = hit.point;
                return;
            }
        }

        WasteItem FindHeldItem()
        {
            if (game == null) return null;
            foreach (var item in game.pool)
            {
                if (item == null || !item.gameObject.activeInHierarchy || item.IsSorted) continue;
                if (GrabUtil.IsHeld(Handle(item))) return item;
            }
            return null;
        }

        GrabUtil.Handle Handle(WasteItem item)
        {
            if (!handles.TryGetValue(item, out var handle))
            {
                handle = GrabUtil.Find(item.gameObject);
                handles[item] = handle;
            }
            return handle;
        }

        // ------------------------------------------------------------------ actions

        void Select(WasteItem item)
        {
            selected = item;
            Hint($"Selected: {item.DisplayName}. Point at a bin and press {Label}.", new Color(1f, 0.9f, 0.4f));
        }

        IEnumerator SendToBin(WasteItem item, SortingBin bin)
        {
            flying = true;
            selected = null;

            // Let go of the item if it is in the hand, and stop it being grabbed during the flight.
            var handle = Handle(item);
            var interactable = handle != null ? handle.interactable as Behaviour : null;
            if (interactable != null) interactable.enabled = false;
            yield return null;

            var body = item.GetComponent<Rigidbody>();
            if (body != null)
            {
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                body.isKinematic = true;
            }

            Vector3 start = item.transform.position;
            Vector3 end = bin.DropPoint;
            float distance = Vector3.Distance(start, end);
            float duration = Mathf.Clamp(distance / flightSpeed, 0.35f, 0.9f);
            float arc = Mathf.Clamp(distance * 0.25f, 0.2f, 0.8f);

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (item == null || !item.gameObject.activeInHierarchy) break;
                float s = t / duration;
                item.transform.position = Vector3.Lerp(start, end, s) + Vector3.up * arc * 4f * s * (1f - s);
                item.transform.Rotate(Vector3.up, 360f * Time.deltaTime, Space.World);
                yield return null;
            }

            if (item != null && item.gameObject.activeInHierarchy)
            {
                item.transform.position = end;
                if (body != null)
                {
                    body.position = end;
                    body.isKinematic = false;
                    body.linearVelocity = Vector3.down;
                }
                // The bin scores the item once it has rested inside for a moment.
            }

            if (interactable != null) interactable.enabled = true;
            flying = false;
        }

        void Hint(string message, Color color)
        {
            if (game != null) game.SetStatus(message, color);
        }

        // ------------------------------------------------------------------ visuals

        void CreateVisuals()
        {
            var lineObj = new GameObject("QuickSortLine");
            lineObj.transform.SetParent(transform, false);
            line = lineObj.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.widthMultiplier = 0.008f;
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            lineInstance = new Material(lineMaterial != null ? lineMaterial : DefaultMaterial());
            line.sharedMaterial = lineInstance;
            line.enabled = false;

            var markerObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            markerObj.name = "QuickSortMarker";
            Destroy(markerObj.GetComponent<Collider>());
            markerObj.transform.SetParent(transform, false);
            markerObj.transform.localScale = Vector3.one * 0.07f;
            markerInstance = new Material(markerMaterial != null ? markerMaterial : DefaultMaterial());
            markerObj.GetComponent<Renderer>().sharedMaterial = markerInstance;
            marker = markerObj.transform;
            marker.gameObject.SetActive(false);
        }

        static Material DefaultMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            return new Material(shader);
        }

        void UpdateVisuals(WasteItem held, Vector3 point, SortingBin binHit)
        {
            // Marker above the selected (yellow) or pointed-at (white) item.
            var markTarget = selected != null ? selected : hovered;
            if (markTarget != null && !flying)
            {
                marker.gameObject.SetActive(true);
                float top = TopOf(markTarget);
                marker.position = new Vector3(markTarget.transform.position.x, top + 0.12f + 0.03f * Mathf.Sin(Time.time * 6f),
                    markTarget.transform.position.z);
                SetColor(markerInstance, selected != null ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 1f, 1f));
            }
            else
            {
                marker.gameObject.SetActive(false);
            }

            // Aim line while an item is selected or held: coloured like the bin it points at.
            bool showLine = !flying && (selected != null || held != null) && aim != CameraTransform();
            line.enabled = showLine;
            if (showLine)
            {
                line.SetPosition(0, aim.position);
                line.SetPosition(1, point);
                SetColor(lineInstance, binHit != null ? WasteCategoryInfo.Tint(binHit.category) * 1.4f : new Color(1f, 0.85f, 0.2f));
            }
        }

        static float TopOf(WasteItem item)
        {
            var renderers = item.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return item.transform.position.y;
            float top = float.MinValue;
            foreach (var r in renderers) top = Mathf.Max(top, r.bounds.max.y);
            return top;
        }

        static void SetColor(Material material, Color color)
        {
            if (material == null) return;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else material.color = color;
        }
    }
}
