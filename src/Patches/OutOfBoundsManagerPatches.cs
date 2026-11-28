using HarmonyLib;
using UnityEngine;

// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global
// ReSharper disable UnusedType.Global

namespace ArtOfRallyPaceNotes.Patches
{
    [HarmonyPatch(typeof(global::OutOfBoundsManager), "FixedUpdate")]
    public static class OutOfBoundsManagerFixedUpdatePatch
    {
        public static void Postfix(int ___CurrentWaypointIndex)
        {
            PaceNoteManager.CurrentWaypointIndex = ___CurrentWaypointIndex;
        }
    }

    [HarmonyPatch(typeof(global::OutOfBoundsManager), nameof(global::OutOfBoundsManager.Start))]
    public static class OutOfBoundsManagerStartPatch
    {
        public static void Postfix(global::OutOfBoundsManager __instance, Vector3[] ____cachedWaypoints)
        {
            // Start() returns early (leaving this null) on scenes without a "Waypoints Parent".
            PaceNoteManager.Owner = __instance;
            PaceNoteManager.Rebuild(____cachedWaypoints);
        }
    }
}
