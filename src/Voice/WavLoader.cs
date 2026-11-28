using System;
using System.IO;
using UnityEngine;

namespace ArtOfRallyPaceNotes.Voice
{
    /// <summary>Minimal RIFF/WAVE reader (8/16/24-bit PCM and 32-bit float) producing an AudioClip.</summary>
    public static class WavLoader
    {
        public static AudioClip Load(string path)
        {
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length < 12 || Tag(bytes, 0) != "RIFF" || Tag(bytes, 8) != "WAVE")
            {
                throw new InvalidDataException("not a RIFF/WAVE file");
            }

            int format = 0, channels = 0, sampleRate = 0, bits = 0;
            int dataOffset = -1, dataLength = 0;
            var pos = 12;
            while (pos + 8 <= bytes.Length)
            {
                var id = Tag(bytes, pos);
                var size = BitConverter.ToInt32(bytes, pos + 4);
                var body = pos + 8;
                if (id == "fmt ")
                {
                    format = BitConverter.ToUInt16(bytes, body);
                    channels = BitConverter.ToUInt16(bytes, body + 2);
                    sampleRate = BitConverter.ToInt32(bytes, body + 4);
                    bits = BitConverter.ToUInt16(bytes, body + 14);
                    if (format == 0xFFFE && size >= 26) format = BitConverter.ToUInt16(bytes, body + 24); // extensible
                }
                else if (id == "data")
                {
                    dataOffset = body;
                    dataLength = Math.Min(size < 0 ? int.MaxValue : size, bytes.Length - body);
                    break;
                }

                pos = body + size + (size & 1);
            }

            if (dataOffset < 0 || channels <= 0 || sampleRate <= 0)
            {
                throw new InvalidDataException("missing fmt or data chunk");
            }

            var bytesPerSample = bits / 8;
            var count = dataLength / bytesPerSample;
            var samples = new float[count];

            for (var i = 0; i < count; i++)
            {
                var o = dataOffset + i * bytesPerSample;
                switch (format)
                {
                    case 1 when bits == 16:
                        samples[i] = BitConverter.ToInt16(bytes, o) / 32768f;
                        break;
                    case 1 when bits == 8:
                        samples[i] = (bytes[o] - 128) / 128f;
                        break;
                    case 1 when bits == 24:
                        samples[i] = ((bytes[o] << 8 | bytes[o + 1] << 16 | bytes[o + 2] << 24) >> 8) / 8388608f;
                        break;
                    case 3 when bits == 32:
                        samples[i] = BitConverter.ToSingle(bytes, o);
                        break;
                    default:
                        throw new InvalidDataException($"unsupported WAV format {format} / {bits}-bit");
                }
            }

            var clip = AudioClip.Create(Path.GetFileNameWithoutExtension(path), count / channels, channels, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static string Tag(byte[] b, int o) =>
            o + 4 <= b.Length ? new string(new[] { (char)b[o], (char)b[o + 1], (char)b[o + 2], (char)b[o + 3] }) : "";
    }
}
