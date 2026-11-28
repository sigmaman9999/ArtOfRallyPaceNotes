using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArtOfRallyPaceNotes.Loader
{
    public static class PaceNoteAssetLoader
    {
        private const string PaceNoteAssetPath = "PaceNoteAssets";

        private static readonly HashSet<string> ImageExtensions =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg" };

        public static Dictionary<string, Texture2D> LoadAssets()
        {
            var textures = new Dictionary<string, Texture2D>();
            var set = Plugin.Settings.AssetSet.Value;
            var directory = Path.Combine(Path.Combine(Plugin.ModPath, PaceNoteAssetPath), set);

            if (!Directory.Exists(directory))
            {
                Plugin.Log.LogError($"Asset set folder not found: {directory}");
                return textures;
            }

            foreach (var file in new DirectoryInfo(directory).GetFiles())
            {
                // Skip .DS_Store, ._AppleDouble files and anything else that isn't an image.
                if (file.Name.StartsWith(".") || !ImageExtensions.Contains(file.Extension)) continue;

                var texture = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                if (!texture.LoadImage(File.ReadAllBytes(file.FullName)))
                {
                    Plugin.Log.LogWarning($"Could not decode image {file.Name}");
                    UnityEngine.Object.Destroy(texture);
                    continue;
                }

                texture.wrapMode = TextureWrapMode.Clamp;
                textures[Path.GetFileNameWithoutExtension(file.Name)] = texture;
            }

            Plugin.Log.LogInfo($"Loaded asset set {set}");
            Plugin.Log.LogInfo($"Supported pace notes: {string.Join(", ", new List<string>(textures.Keys).ToArray())}");

            return textures;
        }
    }
}
