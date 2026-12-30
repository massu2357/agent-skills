// Find.cs: finds components in the open scenes. The call without a sort mode exists in recent versions of Unity 6 only, where the old one is deprecated.
using UnityEngine;

namespace HD2DKit
{
    public static class Find
    {
        public static T[] All<T>(bool inactive = false) where T : Object
        {
            var which = inactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude;
#if UNITY_6000_5_OR_NEWER
            return Object.FindObjectsByType<T>(which);
#else
            return Object.FindObjectsByType<T>(which, FindObjectsSortMode.None);
#endif
        }
    }
}
