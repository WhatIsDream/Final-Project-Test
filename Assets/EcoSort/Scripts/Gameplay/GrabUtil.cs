using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace EcoSort
{
    /// <summary>
    /// Asks the XR Grab Interactable on an object whether it is being held, without referencing
    /// XR Interaction Toolkit types directly (so the code works with XRI 2.x and 3.x).
    /// </summary>
    public static class GrabUtil
    {
        static readonly Dictionary<Type, PropertyInfo> selectedProperty = new Dictionary<Type, PropertyInfo>();

        public class Handle
        {
            public Component interactable;
            public PropertyInfo isSelected;
        }

        public static Handle Find(GameObject go)
        {
            foreach (var component in go.GetComponents<MonoBehaviour>())
            {
                if (component == null) continue;
                var type = component.GetType();
                if (!selectedProperty.TryGetValue(type, out var property))
                {
                    property = type.Name.Contains("Interactable")
                        ? type.GetProperty("isSelected", BindingFlags.Public | BindingFlags.Instance)
                        : null;
                    if (property != null && property.PropertyType != typeof(bool)) property = null;
                    selectedProperty[type] = property;
                }
                if (property != null) return new Handle { interactable = component, isSelected = property };
            }
            return null;
        }

        public static bool IsHeld(Handle handle)
        {
            return handle != null && handle.interactable != null && (bool)handle.isSelected.GetValue(handle.interactable);
        }
    }
}
