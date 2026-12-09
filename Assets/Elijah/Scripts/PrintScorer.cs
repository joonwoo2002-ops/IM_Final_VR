namespace ElijahPrinting
{
    public enum SlotMark
    {
        Correct,        // right character in the right slot, printed dark enough
        WrongCharacter, // a character that does not belong in this print
        WrongPosition,  // a character from this print, but in another slot
        Faint,          // right character, but too little ink or pressure
        Empty           // nothing in the slot
    }

    public class PrintResult
    {
        public string[] expected;
        public string[] actual;
        public float[] strength;
        public SlotMark[] marks;
        public float accuracy;   // 0 to 1. Faint counts as half
        public int stars;        // 1 to 3
        public float seconds;
        public int hints;
    }

    // Compares the print with the target. Plain C#, no Unity objects, so it is easy to test.
    public static class PrintScorer
    {
        public static PrintResult Score(string[] expected, string[] actual, float[] strength,
                                        float faintBelow, float seconds, float parSeconds, int hints)
        {
            int n = expected.Length;
            var r = new PrintResult
            {
                expected = expected,
                actual = actual,
                strength = strength,
                marks = new SlotMark[n],
                seconds = seconds,
                hints = hints
            };

            float points = 0f;
            for (int i = 0; i < n; i++)
            {
                string a = i < actual.Length ? actual[i] : "";
                float s = i < strength.Length ? strength[i] : 0f;

                if (string.IsNullOrEmpty(a))
                {
                    r.marks[i] = SlotMark.Empty;
                }
                else if (a == expected[i])
                {
                    r.marks[i] = s < faintBelow ? SlotMark.Faint : SlotMark.Correct;
                    points += r.marks[i] == SlotMark.Correct ? 1f : 0.5f;
                }
                else
                {
                    r.marks[i] = BelongsElsewhere(a, i, expected, actual) ? SlotMark.WrongPosition : SlotMark.WrongCharacter;
                }
            }

            r.accuracy = n > 0 ? points / n : 0f;

            // 3 stars, minus one each for: not perfect, less than half right, over time, used hints
            int stars = 3;
            if (r.accuracy < 1f) stars--;
            if (r.accuracy < 0.5f) stars--;
            if (parSeconds > 0f && seconds > parSeconds) stars--;
            if (hints > 0) stars--;
            r.stars = stars < 1 ? 1 : stars;

            return r;
        }

        // True if this character is needed in another slot that does not already have it
        static bool BelongsElsewhere(string a, int slot, string[] expected, string[] actual)
        {
            for (int j = 0; j < expected.Length; j++)
            {
                if (j == slot) continue;
                string other = j < actual.Length ? actual[j] : "";
                if (expected[j] == a && other != expected[j]) return true;
            }
            return false;
        }
    }
}
