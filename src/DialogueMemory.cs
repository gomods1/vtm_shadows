namespace ShadowsAccess
{
    /// <summary>
    /// Remembers the last meaningful dialogue line so the player can repeat it on demand
    /// (F3). Unlike the live announcement — which omits the speaker for the "???" narrator to
    /// avoid noise — the repeat always states WHO spoke (a localized "unknown" for "???"),
    /// because identifying the speaker is the whole point of repeating.
    /// </summary>
    public static class DialogueMemory
    {
        private static string _speaker; // raw portraitName ("???", a name, or empty)
        private static string _line;    // cleaned line text

        /// <summary>
        /// Records a dialogue line. Call only for real (letter-bearing) lines — "…" pauses
        /// should not overwrite the last meaningful line.
        /// </summary>
        public static void Set(string speaker, string line)
        {
            _speaker = speaker;
            _line = line;
        }

        /// <summary>
        /// Builds the repeat announcement: "Speaker. Line", using a localized "unknown" when the
        /// speaker has no letters. Returns a localized "no recent dialogue" message if empty.
        /// </summary>
        public static string Repeat()
        {
            if (string.IsNullOrEmpty(_line))
                return Loc.Get("no_dialogue");

            string speaker = HasLetter(_speaker) ? _speaker.Trim() : Loc.Get("unknown_speaker");
            return speaker + ". " + _line;
        }

        private static bool HasLetter(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
                if (char.IsLetter(c)) return true;
            return false;
        }
    }
}
