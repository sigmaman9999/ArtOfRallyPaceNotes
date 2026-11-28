using System;
using System.Collections.Generic;

// Deliberately free of UnityEngine types so the same file can be compiled into the offline
// test harness (tools/Harness) and tuned against waypoints extracted from the real stages.

namespace ArtOfRallyPaceNotes.Generation
{
    public enum Direction
    {
        Left,
        Right
    }

    public sealed class Corner
    {
        /// <summary>First waypoint where the road starts turning.</summary>
        public int StartIndex;

        /// <summary>Tightest waypoint of the corner.</summary>
        public int ApexIndex;

        /// <summary>Last waypoint where the road is still turning.</summary>
        public int EndIndex;

        public Direction Direction;

        /// <summary>Total heading change in degrees (always positive).</summary>
        public float Angle;

        /// <summary>Estimated radius of the tightest part, in metres.</summary>
        public float Radius;

        /// <summary>Length of the turning section in metres.</summary>
        public float Length;

        /// <summary>"1".."6" (1 = tightest, Patterson numbers), or "Sq", "Ac", "Hp".</summary>
        public string Severity;

        public string Key => Severity + (Direction == Direction.Right ? "R" : "L");

        public override string ToString() =>
            $"{Key} @{StartIndex}-{EndIndex} angle {Angle:0}° radius {Radius:0}m length {Length:0}m";
    }

    public sealed class CornerDetectorSettings
    {
        /// <summary>A waypoint counts as "turning" when the smoothed radius there is below this (m).</summary>
        public float TurningRadius = 250f;

        /// <summary>Gaussian smoothing of curvature along the road (m). Removes waypoint jitter.</summary>
        public float SmoothingSigma = 7f;

        /// <summary>Two same-direction bends closer than this (m) are called as one corner.</summary>
        public float MergeGap = 12f;

        /// <summary>Bends with less total heading change than this (degrees) get no call.</summary>
        public float MinimumAngle = 18f;

        /// <summary>Shortest stretch of road (m) used to measure a corner's radius.</summary>
        public float RadiusWindow = 20f;

        /// <summary>Segments longer than this (m) are treated as a gap in the route, not a straight.</summary>
        public float MaxSegmentLength = 80f;

        /// <summary>
        /// Upper radius bounds (m) for severities 1..5; anything wider is a 6.
        /// Tuned against art of rally's stage geometry.
        /// </summary>
        public float[] SeverityRadii = { 20f, 30f, 45f, 65f, 95f };

        /// <summary>Multiplies all radius bounds. Above 1 calls corners tighter, below 1 calls them faster.</summary>
        public float RadiusScale = 1f;
    }

    public static class CornerDetector
    {
        private const float Rad2Deg = 57.29578f;

        public static List<Corner> Detect(float[] x, float[] z, CornerDetectorSettings settings)
        {
            var n = x.Length;
            var corners = new List<Corner>();
            if (n < 3) return corners;

            var s = CumulativeDistance(x, z);
            var seg = new float[n];
            for (var i = 0; i < n - 1; i++) seg[i] = s[i + 1] - s[i];

            // Route discontinuities (e.g. free roam teleports) split the road into pieces.
            var piece = new int[n];
            for (var i = 1; i < n; i++)
            {
                piece[i] = piece[i - 1] + (seg[i - 1] > settings.MaxSegmentLength || seg[i - 1] < 0.01f ? 1 : 0);
            }

            // Signed turn at each waypoint, right positive (same convention as the original mod).
            var theta = new float[n];
            var curvature = new float[n];
            for (var i = 1; i < n - 1; i++)
            {
                if (piece[i - 1] != piece[i] || piece[i] != piece[i + 1]) continue;
                var ax = x[i] - x[i - 1];
                var az = z[i] - z[i - 1];
                var bx = x[i + 1] - x[i];
                var bz = z[i + 1] - z[i];
                theta[i] = -(float)Math.Atan2(ax * bz - az * bx, ax * bx + az * bz);
                curvature[i] = theta[i] / ((seg[i - 1] + seg[i]) / 2f);
            }

            var smooth = Smooth(curvature, s, piece, settings.SmoothingSigma);

            // Find runs of waypoints turning the same way.
            var threshold = 1f / settings.TurningRadius;
            var runs = new List<int[]>();
            var i0 = -1;
            for (var i = 0; i <= n; i++)
            {
                var sign = i < n && Math.Abs(smooth[i]) > threshold ? Math.Sign(smooth[i]) : 0;
                var startSign = i0 >= 0 ? Math.Sign(smooth[i0]) : 0;
                if (i0 >= 0 && (sign != startSign || piece[Math.Min(i, n - 1)] != piece[i0]))
                {
                    runs.Add(new[] { i0, i - 1 });
                    i0 = -1;
                }

                if (i0 < 0 && sign != 0) i0 = i;
            }

            // Merge same-direction runs separated by a very short gap.
            var merged = new List<int[]>();
            foreach (var run in runs)
            {
                if (merged.Count > 0)
                {
                    var last = merged[merged.Count - 1];
                    if (Math.Sign(smooth[last[0]]) == Math.Sign(smooth[run[0]])
                        && piece[last[1]] == piece[run[0]]
                        && s[run[0]] - s[last[1]] < settings.MergeGap)
                    {
                        last[1] = run[1];
                        continue;
                    }
                }

                merged.Add(new[] { run[0], run[1] });
            }

            foreach (var run in merged)
            {
                var corner = Measure(run[0], run[1], theta, smooth, s, settings);
                if (corner != null) corners.Add(corner);
            }

            return corners;
        }

        private static Corner Measure(int a, int b, float[] theta, float[] smooth, float[] s,
            CornerDetectorSettings settings)
        {
            var sign = Math.Sign(smooth[a]);

            // Trim to the waypoints that actually turn in this direction.
            while (a < b && theta[a] * sign <= 0.005f) a++;
            while (b > a && theta[b] * sign <= 0.005f) b--;

            var total = 0f;
            for (var i = a; i <= b; i++) total += theta[i];
            var angle = Math.Abs(total) * Rad2Deg;
            if (total * sign <= 0 || angle < settings.MinimumAngle) return null;

            // Tightest radius: smallest (road length / heading change) over any window of at least
            // RadiusWindow metres. The heading change between segment p->p+1 and q-1->q is the sum
            // of the turns at the waypoints strictly between p and q.
            var lo = Math.Max(a - 1, 0);
            var hi = Math.Min(b + 1, s.Length - 1);
            var radius = float.MaxValue;
            for (var p = lo; p < hi; p++)
            {
                var turn = 0f;
                for (var q = p + 1; q <= hi; q++)
                {
                    if (q - 1 > p) turn += theta[q - 1];
                    var length = s[q] - s[p];
                    if (length < settings.RadiusWindow && !(p == lo && q == hi)) continue;
                    var t = turn * sign;
                    if (t > 0.01f) radius = Math.Min(radius, length / t);
                }
            }

            var apex = a;
            for (var i = a; i <= b; i++)
            {
                if (Math.Abs(smooth[i]) > Math.Abs(smooth[apex])) apex = i;
            }

            var corner = new Corner
            {
                StartIndex = a,
                ApexIndex = apex,
                EndIndex = b,
                Direction = sign > 0 ? Direction.Right : Direction.Left,
                Angle = angle,
                Radius = radius,
                Length = s[hi] - s[lo],
            };
            corner.Severity = Classify(corner, settings);
            return corner;
        }

        public static string Classify(Corner c, CornerDetectorSettings settings)
        {
            var r = c.Radius / settings.RadiusScale;
            var bounds = settings.SeverityRadii;

            if (c.Angle >= 140f && r < bounds[1]) return "Hp";
            if (c.Angle >= 160f && r < bounds[2]) return "Hp"; // open hairpin / loop
            if (c.Angle >= 105f && r < bounds[1]) return "Ac";
            if (c.Angle >= 75f && r < bounds[0] && c.Length < 45f) return "Sq";

            var severity = 6;
            for (var i = 0; i < bounds.Length; i++)
            {
                if (r < bounds[i])
                {
                    severity = i + 1;
                    break;
                }
            }

            // A long corner holds you in the turn and is slower than its radius alone suggests.
            if (c.Angle >= 120f) severity = Math.Max(severity - 1, 1);

            // A short kink is quicker than its radius suggests: you barely have to turn.
            if (c.Angle < 30f) severity = Math.Max(severity, 5);
            else if (c.Angle < 45f) severity = Math.Max(severity, 3);

            return severity.ToString();
        }

        public static float[] CumulativeDistance(float[] x, float[] z)
        {
            var s = new float[x.Length];
            for (var i = 1; i < x.Length; i++)
            {
                var dx = x[i] - x[i - 1];
                var dz = z[i] - z[i - 1];
                s[i] = s[i - 1] + (float)Math.Sqrt(dx * dx + dz * dz);
            }

            return s;
        }

        private static float[] Smooth(float[] values, float[] s, int[] piece, float sigma)
        {
            var n = values.Length;
            var result = new float[n];
            var reach = 3f * sigma;
            var twoSigmaSq = 2f * sigma * sigma;
            for (var i = 0; i < n; i++)
            {
                double sum = 0, weight = 0;
                for (var j = i; j >= 0 && s[i] - s[j] <= reach && piece[j] == piece[i]; j--)
                {
                    var w = Math.Exp(-(s[i] - s[j]) * (s[i] - s[j]) / twoSigmaSq);
                    sum += values[j] * w;
                    weight += w;
                }

                for (var j = i + 1; j < n && s[j] - s[i] <= reach && piece[j] == piece[i]; j++)
                {
                    var w = Math.Exp(-(s[j] - s[i]) * (s[j] - s[i]) / twoSigmaSq);
                    sum += values[j] * w;
                    weight += w;
                }

                result[i] = weight > 0 ? (float)(sum / weight) : 0f;
            }

            return result;
        }
    }
}
