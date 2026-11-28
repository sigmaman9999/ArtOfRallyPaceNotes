using System;
using System.Collections.Generic;
using ArtOfRallyPaceNotes.Generation;
using ArtOfRallyPaceNotes.Loader;
using ArtOfRallyPaceNotes.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ArtOfRallyPaceNotes
{
    public static class PaceNoteManager
    {
        public static Vector3[] Waypoints;
        public static float[] Elevations;
        public static float[] MeanElevations;
        public static float[] Angles;
        public static float[] MeanAngles;
        public static float[] Distances;

        /// <summary>Distance along the route to each waypoint, in metres.</summary>
        public static float[] DistanceAlongRoute;

        /// <summary>Pace notes for the current stage, sorted by StartIndex. Null when none.</summary>
        public static List<PaceNoteCall> Calls;

        public static Rigidbody PlayerBody;

        /// <summary>The stage's OutOfBoundsManager. Unity reports it as null once the stage is unloaded.</summary>
        public static Object Owner;

        public static int CurrentWaypointIndex;

        public static float PlayerSpeed => PlayerBody != null ? PlayerBody.velocity.magnitude : 0f;

        /// <summary>
        /// Called when a stage starts (and when settings are saved). Computes waypoint geometry and
        /// picks hand-written or generated pace notes depending on the configured mode.
        /// </summary>
        public static void Rebuild(Vector3[] waypoints)
        {
            if (waypoints == null || waypoints.Length < 3)
            {
                Plugin.Log.LogWarning("Stage has no waypoints; pace notes disabled for this stage.");
                Waypoints = null;
                Distances = Angles = MeanAngles = Elevations = MeanElevations = DistanceAlongRoute = null;
                Calls = null;
                return;
            }

            var settings = Plugin.Settings;
            var stageKey = GetStageKey();
            var tolerance = settings.DistanceTolerance.Value;
            Plugin.Log.LogInfo($"Stage key: {stageKey ?? "<unknown>"}, WaypointCount: {waypoints.Length}");

            Waypoints = waypoints;
            Distances = PaceNoteGenerator.GetDistances(waypoints);
            Angles = PaceNoteGenerator.GetAngles(waypoints);
            MeanAngles = PaceNoteGenerator.GetMeanValues(Angles, Distances, tolerance);
            Elevations = PaceNoteGenerator.GetElevations(waypoints);
            MeanElevations = PaceNoteGenerator.GetMeanValues(Elevations, Distances, tolerance);

            var x = new float[waypoints.Length];
            var z = new float[waypoints.Length];
            for (var i = 0; i < waypoints.Length; i++)
            {
                x[i] = waypoints[i].x;
                z[i] = waypoints[i].z;
            }

            DistanceAlongRoute = CornerDetector.CumulativeDistance(x, z);

            var mode = settings.PaceNotesMode.Value;
            List<PaceNoteCall> calls = null;

            if (stageKey != null && (mode == PaceNotesMode.Auto || mode == PaceNotesMode.ManualOnly))
            {
                calls = PaceNoteConfigLoader.LoadPaceNoteConfig(stageKey, DistanceAlongRoute);
            }

            if (calls == null && (mode == PaceNotesMode.Auto || mode == PaceNotesMode.GeneratedOnly))
            {
                calls = Generate(x, z);
            }

            Calls = calls;
            PlayerBody = FindPlayerBody();
            PaceNote.ResetStage();
        }

        private static List<PaceNoteCall> Generate(float[] x, float[] z)
        {
            var detectorSettings = new CornerDetectorSettings
            {
                RadiusScale = Plugin.Settings.CornerSeverityBias.Value,
            };
            var corners = CornerDetector.Detect(x, z, detectorSettings);
            var calls = new List<PaceNoteCall>(corners.Count);

            foreach (var corner in corners)
            {
                calls.Add(new PaceNoteCall
                {
                    Key = corner.Key,
                    StartIndex = corner.StartIndex,
                    // Keep the note up until the car reaches the tightest point of the corner.
                    HideIndex = Math.Max(corner.ApexIndex, corner.StartIndex) + 1,
                    UseLead = true,
                    StartDistance = DistanceAlongRoute[corner.StartIndex],
                    EndDistance = DistanceAlongRoute[corner.EndIndex],
                    Description = $"{corner.Angle:0}° r{corner.Radius:0}m",
                });
            }

            Plugin.Log.LogInfo($"Generated {calls.Count} pace notes "
                               + $"({calls.Count / Math.Max(0.1f, DistanceAlongRoute[DistanceAlongRoute.Length - 1] / 1000f):0.0} per km)");
            return calls;
        }

        /// <summary>
        /// The note to show now and, if the corner after it follows closely, that one too.
        /// </summary>
        public static void GetActiveCalls(out PaceNoteCall current, out PaceNoteCall next)
        {
            current = next = null;
            var calls = Calls;
            var route = DistanceAlongRoute;
            if (Owner == null) return; // left the stage
            if (calls == null || route == null || calls.Count == 0) return;

            var index = Mathf.Clamp(CurrentWaypointIndex, 0, route.Length - 1);
            var position = route[index];
            var settings = Plugin.Settings;
            var lead = Mathf.Max(settings.MinimumLeadDistance.Value, PlayerSpeed * settings.LeadTime.Value);

            for (var k = 0; k < calls.Count; k++)
            {
                var call = calls[k];
                if (call.HideIndex <= index) continue;

                var visible = call.UseLead
                    ? call.StartDistance - position <= lead
                    : index >= call.StartIndex;
                if (!visible) return;

                current = call;
                if (settings.ShowNextCorner.Value && k + 1 < calls.Count)
                {
                    var following = calls[k + 1];
                    if (following.UseLead && following.StartDistance - call.EndDistance <= settings.ChainDistance.Value)
                    {
                        next = following;
                    }
                }

                return;
            }
        }

        private static Rigidbody FindPlayerBody()
        {
            try
            {
                return GameEntryPoint.EventManager?.playerManager?.playerRigidBody;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not find the player car, using minimum lead distance: {e.Message}");
                return null;
            }
        }

        private static string GetStageKey()
        {
            try
            {
                // The original used GameModeManager.RallyManager, which is only correct for
                // Custom Rally / Time Attack. This resolves the right data for Career, Free Roam, etc.
                var stage = GameModeManager.GetRallyDataCurrentGameMode()?.GetCurrentStage();
                if (stage == null) return null;
                return $"{AreaManager.GetAreaStringNotLocalized(stage.Area)}_{stage.Name}";
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not determine current stage: {e.Message}");
                return null;
            }
        }
    }
}
