using System.Collections.Generic;
using ArtOfRallyPaceNotes.Settings;
using UnityEngine;

namespace ArtOfRallyPaceNotes
{
    public static class PaceNote
    {
        public static Dictionary<string, Texture2D> Textures;

        private const float FadeInTime = 0.15f;
        private const float FadeOutTime = 0.35f;
        private const float NextNoteScale = 0.62f;
        private const float NextNoteAlpha = 0.85f;

        private static PaceNoteCall _shown;
        private static PaceNoteCall _shownNext;
        private static float _alpha;
        private static int _lastUpdateFrame = -1;
        private static GUIStyle _fallbackStyle;

        private static readonly HashSet<PaceNoteCall> Spoken = new HashSet<PaceNoteCall>();
        private static int _lastIndex;

        /// <summary>Forget what has been shown and spoken (new stage or settings change).</summary>
        public static void ResetStage()
        {
            Spoken.Clear();
            _shown = _shownNext = null;
            _alpha = 0f;
            _lastIndex = 0;
            Plugin.Voice?.Stop();
        }

        public static void Draw()
        {
            var settings = Plugin.Settings;
            UpdateState(settings);

            if (settings.ShowCurrentWaypoint.Value) DrawDebug(settings);

            if (_shown == null || _alpha <= 0f || !settings.ShowIcons.Value) return;

            var size = (float)settings.PaceNoteSize.Value;
            var center = new Vector2(Screen.width * settings.PositionX.Value, Screen.height * settings.PositionY.Value);
            var previousColor = GUI.color;

            GUI.color = new Color(1, 1, 1, _alpha);
            DrawNote(_shown.Key, new Rect(center.x - size / 2, center.y - size / 2, size, size));

            if (_shownNext != null)
            {
                var small = size * NextNoteScale;
                GUI.color = new Color(1, 1, 1, _alpha * NextNoteAlpha);
                DrawNote(_shownNext.Key,
                    new Rect(center.x + size / 2 + size * 0.04f, center.y - small / 2 + (size - small) * 0.25f, small, small));
            }

            GUI.color = previousColor;
        }

        /// <summary>Advance fades once per frame (OnGUI runs several times per frame).</summary>
        private static void UpdateState(PaceNotesSettings settings)
        {
            if (Time.frameCount == _lastUpdateFrame) return;
            _lastUpdateFrame = Time.frameCount;
            var dt = Time.unscaledDeltaTime;

            PaceNoteCall current = null, next = null;
            if (settings.PaceNotesMode.Value != PaceNotesMode.Off)
            {
                PaceNoteManager.GetActiveCalls(out current, out next);
            }

            // Car reset back down the road: allow the corners ahead to be called again.
            var index = PaceNoteManager.CurrentWaypointIndex;
            if (index < _lastIndex - 3)
            {
                Spoken.RemoveWhere(call => call.HideIndex > index);
                Plugin.Voice?.Stop();
            }

            _lastIndex = index;

            if (current != null)
            {
                if (current != _shown)
                {
                    _shown = current;
                    _alpha = 0f;
                }

                if (!Spoken.Contains(current))
                {
                    var chained = settings.VoiceChains.Value && next != null && !Spoken.Contains(next) ? next : null;
                    if (settings.VoiceEnabled.Value) Plugin.Voice?.Say(current.Key, chained?.Key);
                    Spoken.Add(current);
                    if (chained != null) Spoken.Add(chained);
                }

                _shownNext = next;
                _alpha = Mathf.Min(1f, _alpha + dt / FadeInTime);
            }
            else if (_shown != null)
            {
                _alpha = Mathf.Max(0f, _alpha - dt / FadeOutTime);
                if (_alpha <= 0f) _shown = _shownNext = null;
            }
        }

        private static void DrawNote(string key, Rect rect)
        {
            if (Textures != null && Textures.TryGetValue(key, out var texture))
            {
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
                return;
            }

            // No image for this note (e.g. a custom CSV name): show it as text instead.
            if (_fallbackStyle == null)
            {
                _fallbackStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                };
            }

            _fallbackStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(rect.height * 0.3f));
            GUI.Box(rect, key, _fallbackStyle);
        }

        private static void DrawDebug(PaceNotesSettings settings)
        {
            var index = PaceNoteManager.CurrentWaypointIndex;
            var tolerance = settings.DistanceTolerance.Value;
            var lead = Mathf.Max(settings.MinimumLeadDistance.Value, PaceNoteManager.PlayerSpeed * settings.LeadTime.Value);
            GUI.Label(
                new Rect(4, 4, 360, 220),
                $"Waypoint {index}  ({At(PaceNoteManager.DistanceAlongRoute, index):0} m)\n"
                + $"∠{At(PaceNoteManager.Angles, index):F}° "
                + $"∑{At(PaceNoteManager.MeanAngles, index):F}° "
                + $"@ {tolerance:F}m\n"
                + $"↕{At(PaceNoteManager.Elevations, index):F}m "
                + $"∑{At(PaceNoteManager.MeanElevations, index):F}m "
                + $"@ {tolerance:F}m\n"
                + $"↔{At(PaceNoteManager.Distances, index):F}m\n"
                + $"Speed {PaceNoteManager.PlayerSpeed * 3.6f:0} km/h, lead {lead:0} m\n"
                + $"Pace Note: {_shown?.Key} {_shown?.Description}"
                + (_shownNext != null ? $"  then {_shownNext.Key}" : "") + "\n"
                + $"Notes on stage: {PaceNoteManager.Calls?.Count ?? 0}"
            );
        }

        private static T At<T>(T[] array, int index) =>
            array != null && index >= 0 && index < array.Length ? array[index] : default;
    }
}
