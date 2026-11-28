using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ArtOfRallyPaceNotes.Generation;

// Usage: Harness <waypoints-dir> <out-dir>
// Each input is a JSON array of {name,x,y,z,s} waypoints as stored in the scene (first one is skipped,
// matching OutOfBoundsManager.Start). Writes <level>.corners.json and prints a summary.
var inDir = args[0];
var outDir = args[1];
Directory.CreateDirectory(outDir);
var settings = new CornerDetectorSettings();
var histogram = new SortedDictionary<string, int>();
double totalKm = 0;
int totalCorners = 0;

foreach (var file in Directory.GetFiles(inDir, "level*.json").OrderBy(f => int.Parse(new string(Path.GetFileName(f).Where(char.IsDigit).ToArray()))))
{
    var doc = JsonDocument.Parse(File.ReadAllText(file)).RootElement.EnumerateArray().Skip(1).ToArray();
    var x = doc.Select(e => (float)e.GetProperty("x").GetDouble()).ToArray();
    var z = doc.Select(e => (float)e.GetProperty("z").GetDouble()).ToArray();
    var s = CornerDetector.CumulativeDistance(x, z);
    var maxSeg = Enumerable.Range(0, x.Length - 1).Max(i => s[i + 1] - s[i]);
    if (maxSeg > settings.MaxSegmentLength) continue; // free roam maps, not stages

    var corners = CornerDetector.Detect(x, z, settings);
    var km = s[s.Length - 1] / 1000.0;
    totalKm += km;
    totalCorners += corners.Count;
    foreach (var c in corners) histogram[c.Severity] = histogram.GetValueOrDefault(c.Severity) + 1;

    var name = Path.GetFileNameWithoutExtension(file);
    File.WriteAllText(Path.Combine(outDir, name + ".corners.json"), JsonSerializer.Serialize(corners.Select(c => new
    {
        c.StartIndex, c.ApexIndex, c.EndIndex, c.Key, c.Angle, c.Radius, c.Length
    })));
    var gaps = corners.Zip(corners.Skip(1), (a, b) => s[b.StartIndex] - s[a.EndIndex]).ToArray();
    Console.WriteLine($"{name,-8} {km,5:0.0} km  {corners.Count,4} calls  {corners.Count / km,5:0.0}/km  " +
                      $"median gap {(gaps.Length > 0 ? gaps.OrderBy(g => g).ElementAt(gaps.Length / 2) : 0),5:0} m");
}

Console.WriteLine($"\nTOTAL {totalKm:0} km, {totalCorners} calls, {totalCorners / totalKm:0.0}/km");
foreach (var kv in histogram) Console.WriteLine($"  {kv.Key,-3} {kv.Value,5}  {100.0 * kv.Value / totalCorners,5:0.0}%");
