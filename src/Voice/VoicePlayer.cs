using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArtOfRallyPaceNotes.Voice
{
    /// <summary>
    /// Speaks pace notes from a voice pack: VoicePacks/&lt;pack&gt;/&lt;NoteKey&gt;.wav (e.g. 3R.wav, HpL.wav)
    /// plus into.wav for chained corners. Missing files are simply skipped.
    /// </summary>
    public class VoicePlayer
    {
        private const string VoicePackPath = "VoicePacks";
        private const string IntoKey = "into";

        /// <summary>If the co-driver falls this far behind, older calls are dropped.</summary>
        private const int MaxQueuedClips = 3;

        private readonly AudioSource _source;
        private readonly Queue<AudioClip> _queue = new Queue<AudioClip>();
        private Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        public VoicePlayer(GameObject host)
        {
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f; // 2D: always in your ears, like a co-driver
            _source.bypassEffects = true;
            _source.bypassListenerEffects = true;
            _source.bypassReverbZones = true;
            _source.ignoreListenerPause = true;
            _source.priority = 0;
        }

        public int ClipCount => _clips.Count;

        public void LoadPack(string pack)
        {
            foreach (var clip in _clips.Values) UnityEngine.Object.Destroy(clip);
            _clips = new Dictionary<string, AudioClip>();
            _queue.Clear();

            var directory = Path.Combine(Path.Combine(Plugin.ModPath, VoicePackPath), pack);
            if (!Directory.Exists(directory))
            {
                Plugin.Log.LogWarning($"Voice pack folder not found: {directory}. Run the installer to generate one.");
                return;
            }

            foreach (var file in new DirectoryInfo(directory).GetFiles("*.wav"))
            {
                if (file.Name.StartsWith(".")) continue;
                try
                {
                    _clips[Path.GetFileNameWithoutExtension(file.Name)] = WavLoader.Load(file.FullName);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning($"Could not load voice clip {file.Name}: {e.Message}");
                }
            }

            Plugin.Log.LogInfo($"Loaded voice pack {pack} ({_clips.Count} clips)");
        }

        /// <summary>Queue a call, optionally chained ("3R into 4L").</summary>
        public void Say(string key, string nextKey)
        {
            if (!_clips.TryGetValue(key, out var clip)) return;

            // A new call makes anything still waiting out of date.
            while (_queue.Count >= MaxQueuedClips) _queue.Dequeue();

            _queue.Enqueue(clip);
            if (nextKey != null && _clips.TryGetValue(nextKey, out var nextClip))
            {
                if (_clips.TryGetValue(IntoKey, out var into)) _queue.Enqueue(into);
                _queue.Enqueue(nextClip);
            }
        }

        public void Stop()
        {
            _queue.Clear();
            _source.Stop();
        }

        public void Update(float volume)
        {
            _source.volume = volume;
            if (_source.isPlaying || _queue.Count == 0) return;
            _source.clip = _queue.Dequeue();
            _source.Play();
        }
    }
}
