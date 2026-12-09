using UnityEngine;

namespace ElijahPrinting
{
    // Text and settings for one level, shown on the result panel.
    // Create one with right-click in the Project window > Create > Elijah Printing > Level Info.
    // The target characters come from the frame's slots, so they are not repeated here.
    [CreateAssetMenu(menuName = "Elijah Printing/Level Info", fileName = "LevelInfo")]
    public class LevelInfo : ScriptableObject
    {
        [Tooltip("Shown in the panel title, e.g. Lv.1")]
        public string levelName = "Lv.1";

        [Tooltip("How the characters are read, e.g. jik-ji-sim-che. English letters only (the shared font has no Hangul yet)")]
        public string reading = "";

        [Tooltip("What the characters mean, in English")]
        public string meaning = "";

        [Tooltip("The knowledge card shown after the level")]
        [TextArea(3, 6)] public string knowledgeCard = "";

        [Tooltip("Finish within this many seconds for the time star. 0 = no time limit")]
        public float parTimeSeconds = 180f;
    }
}
