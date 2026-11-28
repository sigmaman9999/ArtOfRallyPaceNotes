using BepInEx.Configuration;
using UnityEngine;

namespace ArtOfRallyPaceNotes.Settings
{
    public enum PaceNotesMode
    {
        Off,
        Auto,
        ManualOnly,
        GeneratedOnly
    }

    /// <summary>
    /// Same settings as the original UMM ModSettings, stored in
    /// BepInEx/config/com.theaninova.artofrally.pacenotes.cfg instead.
    /// </summary>
    public class PaceNotesSettings
    {
        public readonly ConfigFile File;

        public readonly ConfigEntry<PaceNotesMode> PaceNotesMode;
        public readonly ConfigEntry<bool> ShowCurrentWaypoint;
        public readonly ConfigEntry<string> AssetSet;
        public readonly ConfigEntry<string> ConfigSet;

        public readonly ConfigEntry<int> PaceNoteSize;
        public readonly ConfigEntry<float> PositionY;
        public readonly ConfigEntry<float> PositionX;

        public readonly ConfigEntry<float> DistanceTolerance;
        public readonly ConfigEntry<float> CornerSeverityBias;

        public readonly ConfigEntry<float> LeadTime;
        public readonly ConfigEntry<float> MinimumLeadDistance;
        public readonly ConfigEntry<bool> ShowNextCorner;
        public readonly ConfigEntry<float> ChainDistance;

        public readonly ConfigEntry<bool> ShowIcons;
        public readonly ConfigEntry<bool> VoiceEnabled;
        public readonly ConfigEntry<string> VoicePack;
        public readonly ConfigEntry<float> VoiceVolume;
        public readonly ConfigEntry<bool> VoiceChains;

        public readonly ConfigEntry<KeyCode> MenuKey;
        public readonly ConfigEntry<bool> MenuKeyNeedsModifier;

        public PaceNotesSettings(ConfigFile config)
        {
            File = config;

            PaceNotesMode = config.Bind("Modes", "PaceNotesMode", Settings.PaceNotesMode.Auto,
                "Off: no pace notes. Auto: hand-written CSV if one exists, otherwise auto-generated. "
                + "ManualOnly: only hand-written CSV. GeneratedOnly: always auto-generate.");
            ShowCurrentWaypoint = config.Bind("Modes", "ShowCurrentWaypoint", false,
                "Show waypoint index and geometry in the top-left corner (useful for writing CSV pace notes).");
            AssetSet = config.Bind("Modes", "AssetSet", "default",
                "Folder name inside PaceNoteAssets/ to load images from.");
            ConfigSet = config.Bind("Modes", "ConfigSet", "default",
                "Folder name inside PaceNoteConfigs/ to load CSV pace notes from.");

            PaceNoteSize = config.Bind("Positioning", "PaceNoteSize", 200,
                new ConfigDescription("Size of the pace note image in pixels.",
                    new AcceptableValueRange<int>(1, 1000)));
            PositionY = config.Bind("Positioning", "PositionY", 0.25f,
                new ConfigDescription("Vertical position (0 = top, 1 = bottom).",
                    new AcceptableValueRange<float>(0f, 1f)));
            PositionX = config.Bind("Positioning", "PositionX", 0.5f,
                new ConfigDescription("Horizontal position (0 = left, 1 = right).",
                    new AcceptableValueRange<float>(0f, 1f)));

            DistanceTolerance = config.Bind("Auto Generation", "DistanceTolerance", 10f,
                "Distance in metres over which corner angles are summed for the debug display.");
            CornerSeverityBias = config.Bind("Auto Generation", "CornerSeverityBias", 1f,
                new ConfigDescription("Above 1 calls corners tighter (lower numbers), below 1 calls them faster.",
                    new AcceptableValueRange<float>(0.5f, 2f)));

            LeadTime = config.Bind("Timing", "LeadTime", 2.5f,
                new ConfigDescription("Seconds ahead of a corner (at your current speed) that its note appears.",
                    new AcceptableValueRange<float>(0.5f, 6f)));
            MinimumLeadDistance = config.Bind("Timing", "MinimumLeadDistance", 50f,
                new ConfigDescription("Notes always appear at least this many metres before the corner.",
                    new AcceptableValueRange<float>(0f, 300f)));
            ShowNextCorner = config.Bind("Timing", "ShowNextCorner", true,
                "Show the following corner as a smaller icon when it comes right after the current one.");
            ChainDistance = config.Bind("Timing", "ChainDistance", 40f,
                new ConfigDescription("Corners closer than this (m) are shown together.",
                    new AcceptableValueRange<float>(0f, 150f)));

            ShowIcons = config.Bind("Display", "ShowIcons", true,
                "Draw pace note icons on screen. Turn off for voice-only notes.");

            VoiceEnabled = config.Bind("Voice", "VoiceEnabled", true, "Speak pace notes out loud.");
            VoicePack = config.Bind("Voice", "VoicePack", "default",
                "Folder name inside VoicePacks/ with <Note>.wav files (3R.wav, HpL.wav, into.wav, ...).");
            VoiceVolume = config.Bind("Voice", "VoiceVolume", 0.9f,
                new ConfigDescription("Co-driver volume.", new AcceptableValueRange<float>(0f, 1f)));
            VoiceChains = config.Bind("Voice", "VoiceChains", true,
                "Say \"into\" and the next corner when two corners come close together.");

            MenuKey = config.Bind("Menu", "MenuKey", KeyCode.F10,
                "Key that opens the settings window. On Mac keyboards you may need to hold fn for F-keys.");
            MenuKeyNeedsModifier = config.Bind("Menu", "MenuKeyNeedsModifier", true,
                "If true, Ctrl or Cmd must be held together with MenuKey.");
        }

        public string MenuShortcutDescription =>
            MenuKeyNeedsModifier.Value ? $"Ctrl/Cmd + {MenuKey.Value}" : MenuKey.Value.ToString();
    }
}
