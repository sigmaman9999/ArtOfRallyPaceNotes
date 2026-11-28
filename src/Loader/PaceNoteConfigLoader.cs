using System;
using System.Collections.Generic;
using System.IO;

namespace ArtOfRallyPaceNotes.Loader
{
    public static class PaceNoteConfigLoader
    {
        private const string PaceNoteConfigPath = "PaceNoteConfigs";

        /// <summary>
        /// Loads PaceNoteConfigs/&lt;set&gt;/&lt;stage&gt;.csv (lines of "start,end,Note"), or returns null if
        /// there is none. Each line shows Note while the car is between waypoints start and end.
        /// </summary>
        public static List<PaceNoteCall> LoadPaceNoteConfig(string stage, float[] distanceAlongRoute)
        {
            var set = Plugin.Settings.ConfigSet.Value;
            var path = Path.Combine(Path.Combine(Path.Combine(Plugin.ModPath, PaceNoteConfigPath), set), $"{stage}.csv");

            if (!File.Exists(path))
            {
                Plugin.Log.LogInfo($"No pace note file for stage {stage} (tried set {set})");
                return null;
            }

            var count = distanceAlongRoute.Length;
            var calls = new List<PaceNoteCall>();
            var lineNumber = 0;

            foreach (var rawLine in File.ReadAllLines(path))
            {
                lineNumber++;
                var line = rawLine.Trim().TrimStart('﻿');
                if (line.Length == 0 || line.StartsWith("#")) continue;

                try
                {
                    var entries = line.Split(',');
                    var start = Math.Max(0, int.Parse(entries[0].Trim()));
                    var end = Math.Min(count, int.Parse(entries[1].Trim()));
                    if (start >= end) continue;

                    calls.Add(new PaceNoteCall
                    {
                        Key = entries[2].Trim(),
                        StartIndex = start,
                        HideIndex = end,
                        UseLead = false,
                        StartDistance = distanceAlongRoute[start],
                        EndDistance = distanceAlongRoute[end - 1],
                        Description = "from CSV",
                    });
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"{Path.GetFileName(path)}:{lineNumber}: could not parse \"{rawLine}\" ({e.Message})");
                }
            }

            calls.Sort((a, b) => a.StartIndex.CompareTo(b.StartIndex));
            Plugin.Log.LogInfo($"Loaded {calls.Count} pace notes from {path}");
            return calls;
        }
    }
}
