using UnityEngine;

namespace ArtOfRallyPaceNotes
{
    /// <summary>Per-waypoint geometry used by the "Show Current Waypoint" debug overlay.</summary>
    public static class PaceNoteGenerator
    {
        public static float[] GetMeanValues(float[] values, float[] distances, float tolerance)
        {
            var result = new float[values.Length];

            for (var j = 0; j < values.Length; j++)
            {
                result[j] = values[j];
                var distance = distances[j];
                for (var z = j; distance < tolerance && z < values.Length; z++)
                {
                    distance += distances[z];
                    result[j] += values[z];
                }
            }

            return result;
        }

        public static float[] GetDistances(Vector3[] positions)
        {
            var distances = new float[positions.Length];
            for (var i = 0; i < distances.Length - 1; i++)
            {
                distances[i] = Vector3.Distance(positions[i], positions[i + 1]);
            }

            return distances;
        }

        public static float[] GetAngles(Vector3[] positions)
        {
            var angles = new float[positions.Length];
            for (var i = 1; i < angles.Length - 1; i++)
            {
                var a = positions[i] - positions[i - 1];
                var b = positions[i + 1] - positions[i];
                angles[i] = -Vector2.SignedAngle(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            }

            return angles;
        }

        public static float[] GetElevations(Vector3[] positions)
        {
            var elevations = new float[positions.Length];
            for (var i = 1; i < elevations.Length; i++)
            {
                elevations[i] = positions[i].y - positions[i - 1].y;
            }

            return elevations;
        }
    }
}
