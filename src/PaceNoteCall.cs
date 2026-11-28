namespace ArtOfRallyPaceNotes
{
    /// <summary>One pace note on the current stage, either generated or from a CSV file.</summary>
    public sealed class PaceNoteCall
    {
        /// <summary>Image / note name, e.g. "3R", "HpL".</summary>
        public string Key;

        /// <summary>Waypoint where the corner starts (generated) or the note starts showing (CSV).</summary>
        public int StartIndex;

        /// <summary>The note is hidden once the car reaches this waypoint.</summary>
        public int HideIndex;

        /// <summary>Generated calls appear ahead of the corner, based on speed. CSV calls show exactly in their range.</summary>
        public bool UseLead;

        /// <summary>Distance along the route of StartIndex / of the corner's end, in metres.</summary>
        public float StartDistance;
        public float EndDistance;

        /// <summary>Extra info for the debug overlay.</summary>
        public string Description;
    }
}
