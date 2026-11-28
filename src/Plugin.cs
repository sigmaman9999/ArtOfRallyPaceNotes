using System.IO;
using System.Reflection;
using ArtOfRallyPaceNotes.Loader;
using ArtOfRallyPaceNotes.Settings;
using ArtOfRallyPaceNotes.Voice;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ArtOfRallyPaceNotes
{
    /// <summary>
    /// BepInEx entry point. Replaces the Unity Mod Manager <c>Main.Load</c> entry of the original mod,
    /// since Unity Mod Manager has no macOS support.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.theaninova.artofrally.pacenotes";
        public const string PluginName = "Pace Notes";
        public const string PluginVersion = "2.1.0";

        public static PaceNotesSettings Settings;
        public static ManualLogSource Log;

        /// <summary>Folder that holds PaceNoteAssets/ and PaceNoteConfigs/ (the plugin's own folder).</summary>
        public static string ModPath;

        public static VoicePlayer Voice;

        private SettingsWindow _settingsWindow;

        private void Awake()
        {
            Log = Logger;
            ModPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            Settings = new PaceNotesSettings(Config);
            _settingsWindow = new SettingsWindow(Settings);

            PaceNote.Textures = PaceNoteAssetLoader.LoadAssets();
            Voice = new VoicePlayer(gameObject);
            Voice.LoadPack(Settings.VoicePack.Value);

            new Harmony(PluginGuid).PatchAll(Assembly.GetExecutingAssembly());

            Log.LogInfo($"{PluginName} {PluginVersion} loaded from {ModPath}. "
                        + $"Press {Settings.MenuShortcutDescription} in game for settings.");
        }

        private void Update()
        {
            if (Settings.VoiceEnabled.Value) Voice.Update(Settings.VoiceVolume.Value);
            else Voice.Stop();
        }

        private void OnGUI()
        {
            _settingsWindow.HandleInput(Event.current);
            PaceNote.Draw();
            _settingsWindow.Draw();
        }

        /// <summary>Reload textures and pace notes after settings change (the original mod's "Save").</summary>
        public static void ApplySettings()
        {
            PaceNote.Textures = PaceNoteAssetLoader.LoadAssets();
            Voice.LoadPack(Settings.VoicePack.Value);
            if (PaceNoteManager.Waypoints != null)
            {
                PaceNoteManager.Rebuild(PaceNoteManager.Waypoints);
            }
        }
    }
}
