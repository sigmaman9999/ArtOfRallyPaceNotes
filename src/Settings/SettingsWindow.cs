using System;
using UnityEngine;

namespace ArtOfRallyPaceNotes.Settings
{
    /// <summary>
    /// In-game IMGUI settings window. Stands in for the Unity Mod Manager menu (Ctrl+F10) that
    /// the original mod relied on, which does not exist on macOS.
    /// </summary>
    public class SettingsWindow
    {
        private const int WindowId = 0x5ACE_0001;

        private readonly PaceNotesSettings _settings;
        private Rect _rect = new Rect(40, 40, 420, 0);
        private bool _visible;

        private string _assetSetBuffer;
        private string _configSetBuffer;
        private string _voicePackBuffer;
        private string _toleranceBuffer;
        private float _biasBuffer = 1f;

        private bool _prevCursorVisible;
        private CursorLockMode _prevLockState;

        public SettingsWindow(PaceNotesSettings settings)
        {
            _settings = settings;
        }

        public void HandleInput(Event e)
        {
            if (e == null || e.type != EventType.KeyDown || e.keyCode != _settings.MenuKey.Value) return;
            if (_settings.MenuKeyNeedsModifier.Value && !(e.control || e.command)) return;

            SetVisible(!_visible);
            e.Use();
        }

        private void SetVisible(bool visible)
        {
            if (visible == _visible) return;
            _visible = visible;

            if (visible)
            {
                _assetSetBuffer = _settings.AssetSet.Value;
                _configSetBuffer = _settings.ConfigSet.Value;
                _voicePackBuffer = _settings.VoicePack.Value;
                _toleranceBuffer = _settings.DistanceTolerance.Value.ToString("0.##");
                _biasBuffer = _settings.CornerSeverityBias.Value;
                _prevCursorVisible = Cursor.visible;
                _prevLockState = Cursor.lockState;
            }
            else
            {
                Cursor.visible = _prevCursorVisible;
                Cursor.lockState = _prevLockState;
            }
        }

        public void Draw()
        {
            if (!_visible) return;

            // The game hides/locks the cursor while driving; keep it usable while the window is open.
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            _rect.height = 0; // let GUILayout size it
            _rect = GUILayout.Window(WindowId, _rect, DrawContents, $"{Plugin.PluginName} {Plugin.PluginVersion}");
        }

        private void DrawContents(int id)
        {
            GUILayout.Label("<b>Modes</b>");
            var modes = Enum.GetNames(typeof(PaceNotesMode));
            var current = (int)_settings.PaceNotesMode.Value;
            var selected = GUILayout.Toolbar(current, modes);
            if (selected != current)
            {
                _settings.PaceNotesMode.Value = (PaceNotesMode)selected;
                Plugin.ApplySettings();
            }

            _settings.ShowCurrentWaypoint.Value =
                GUILayout.Toggle(_settings.ShowCurrentWaypoint.Value, " Show Current Waypoint");

            _settings.ShowIcons.Value = GUILayout.Toggle(_settings.ShowIcons.Value, " Show Icons");
            _assetSetBuffer = LabeledField("Asset Set", _assetSetBuffer);
            _configSetBuffer = LabeledField("Config Set", _configSetBuffer);

            GUILayout.Space(8);
            GUILayout.Label("<b>Voice</b>");
            _settings.VoiceEnabled.Value = GUILayout.Toggle(_settings.VoiceEnabled.Value,
                $" Speak pace notes ({Plugin.Voice?.ClipCount ?? 0} clips loaded)");
            _settings.VoiceVolume.Value = Mathf.Round(100f *
                LabeledSlider($"Volume ({_settings.VoiceVolume.Value * 100:0}%)", _settings.VoiceVolume.Value, 0f, 1f)) / 100f;
            _settings.VoiceChains.Value = GUILayout.Toggle(_settings.VoiceChains.Value, " Say \"into\" for close corners");
            _voicePackBuffer = LabeledField("Voice Pack", _voicePackBuffer);
            if (GUILayout.Button("Test voice (\"three right into four left\")"))
            {
                Plugin.Voice?.Say("3R", "4L");
            }

            GUILayout.Space(8);
            GUILayout.Label("<b>Positioning</b>");
            _settings.PaceNoteSize.Value = Mathf.RoundToInt(
                LabeledSlider($"Pace Note Size ({_settings.PaceNoteSize.Value}px)", _settings.PaceNoteSize.Value, 1, 1000));
            _settings.PositionY.Value =
                LabeledSlider($"Position Y ({_settings.PositionY.Value:0.00})", _settings.PositionY.Value, 0, 1);
            _settings.PositionX.Value =
                LabeledSlider($"Position X ({_settings.PositionX.Value:0.00})", _settings.PositionX.Value, 0, 1);

            GUILayout.Space(8);
            GUILayout.Label("<b>Timing</b>");
            _settings.LeadTime.Value = Mathf.Round(10f *
                LabeledSlider($"Lead Time ({_settings.LeadTime.Value:0.0}s)", _settings.LeadTime.Value, 0.5f, 6f)) / 10f;
            _settings.MinimumLeadDistance.Value = Mathf.Round(
                LabeledSlider($"Min Lead ({_settings.MinimumLeadDistance.Value:0}m)", _settings.MinimumLeadDistance.Value, 0f, 300f));
            _settings.ShowNextCorner.Value =
                GUILayout.Toggle(_settings.ShowNextCorner.Value, " Show next corner when close");
            _settings.ChainDistance.Value = Mathf.Round(
                LabeledSlider($"Chain Distance ({_settings.ChainDistance.Value:0}m)", _settings.ChainDistance.Value, 0f, 150f));

            GUILayout.Space(8);
            GUILayout.Label("<b>Auto Generation</b>");
            _biasBuffer = Mathf.Round(20f *
                LabeledSlider($"Severity Bias ({_biasBuffer:0.00})", _biasBuffer, 0.5f, 2f)) / 20f;
            GUILayout.Label("<size=10>Higher = corners called tighter. Applied on Save.</size>");
            _toleranceBuffer = LabeledField("Debug Tolerance (m)", _toleranceBuffer);

            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save"))
            {
                _settings.AssetSet.Value = _assetSetBuffer.Trim();
                _settings.ConfigSet.Value = _configSetBuffer.Trim();
                _settings.VoicePack.Value = _voicePackBuffer.Trim();
                _settings.CornerSeverityBias.Value = _biasBuffer;
                if (float.TryParse(_toleranceBuffer, out var tolerance))
                {
                    _settings.DistanceTolerance.Value = tolerance;
                }

                _settings.File.Save();
                Plugin.ApplySettings();
            }

            if (GUILayout.Button("Close")) SetVisible(false);
            GUILayout.EndHorizontal();

            GUILayout.Label($"<size=10>Toggle with {_settings.MenuShortcutDescription}</size>");
            GUI.DragWindow();
        }

        private static string LabeledField(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(160));
            var result = GUILayout.TextField(value ?? "");
            GUILayout.EndHorizontal();
            return result;
        }

        private static float LabeledSlider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(160));
            var result = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return result;
        }
    }
}
