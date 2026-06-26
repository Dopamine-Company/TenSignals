using UnityEngine;

namespace TenSignals
{
    /// <summary>M3 임시 단어 표시 (IMGUI). 표현자=정답 단어, 정답자=마스크(●).</summary>
    public class WordDisplay : MonoBehaviour
    {
        static string s_Text = "(no word)";

        public static void SetSecret(string word) => s_Text = $"WORD: {word}";
        public static void SetMasked(int length) => s_Text = "MASK: " + new string('●', Mathf.Max(0, length));

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(260, 240, 320, 60), GUI.skin.box);
            GUILayout.Label(s_Text);
            GUILayout.EndArea();
        }
    }
}
