using UnityEngine;

namespace TenSignals
{
    /// <summary>M4 임시 표현자 UI (IMGUI). Role==Expresser면 F1~F10 버튼 → FireSignalRpc.</summary>
    public class ExpresserUI : MonoBehaviour
    {
        const int k_SlotCount = 10;

        void OnGUI()
        {
            var local = PlayerRole_Net.Local;
            if (local == null || local.Role.Value != PlayerRole.Expresser)
            {
                return;
            }
            if (SignalRelay.Instance == null)
            {
                return;
            }

            var palette = PaletteNet.Instance;
            GUILayout.BeginArea(new Rect(600, 10, 220, 320), GUI.skin.box);
            GUILayout.Label("EXPRESSER — Signals");
            for (int i = 0; i < k_SlotCount; i++)
            {
                int emoji = palette != null ? palette.GetEmojiIndex(i) : -1;
                if (GUILayout.Button($"F{i + 1}   →  emoji {emoji}"))
                {
                    SignalRelay.Instance.FireSignalRpc(i);
                }
            }
            GUILayout.EndArea();
        }
    }
}
