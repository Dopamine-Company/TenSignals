using Unity.Netcode;
using UnityEngine;

namespace TenSignals
{
    /// <summary>
    /// M1 임시 HUD (IMGUI). 현재 페이즈/타이머/점수를 표시 + 호스트 전용 Next Phase 버튼.
    /// GameStateNet.Instance(복제된 NetVar)를 읽으므로 host/client 양쪽 동일 표시.
    /// </summary>
    public class PhaseHud : MonoBehaviour
    {
        void OnGUI()
        {
            var state = GameStateNet.Instance;
            if (state == null)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(260, 10, 240, 220), GUI.skin.box);
            GUILayout.Label($"Phase: {state.CurrentPhase.Value}");
            GUILayout.Label($"Timer: {state.Timer.Value:F1}");
            GUILayout.Label($"Round: {state.Round.Value}");
            GUILayout.Label($"Score: {state.ScoreA.Value} : {state.ScoreB.Value}");
            GUILayout.Label($"WordIndex: {state.WordIndex.Value}");

            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer && GameFlowServer.Instance != null)
            {
                if (GUILayout.Button("Next Phase"))
                {
                    GameFlowServer.Instance.RequestNextPhaseRpc();
                }
            }

            GUILayout.EndArea();
        }
    }
}
