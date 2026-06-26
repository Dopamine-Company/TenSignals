using UnityEngine;

namespace TenSignals
{
    /// <summary>
    /// M5 임시 팔레트 에디터 (IMGUI). Meeting 페이즈에서 10슬롯 EmojiIndex 설정.
    /// NetworkList를 매 프레임 직접 읽음(복제 자동 반영). 실제 Twemoji 피커는 M8.
    /// </summary>
    public class PaletteEditorUI : MonoBehaviour
    {
        const int k_EmojiChoices = 6; // 플레이스홀더 후보 수 (0~5 순환)

        void OnGUI()
        {
            var state = GameStateNet.Instance;
            var palette = PaletteNet.Instance;
            if (state == null || palette == null)
            {
                return;
            }
            if (state.CurrentPhase.Value != Phase.Meeting)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(600, 10, 240, 430), GUI.skin.box);
            GUILayout.Label("MEETING — Palette");
            for (int i = 0; i < palette.Slots.Count; i++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"F{i + 1}:  emoji {palette.Slots[i].EmojiIndex}", GUILayout.Width(140));
                if (GUILayout.Button("cycle"))
                {
                    int next = (palette.Slots[i].EmojiIndex + 1) % k_EmojiChoices;
                    palette.SetSlotRpc(i, next);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }
    }
}
