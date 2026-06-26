using UnityEngine;

namespace TenSignals
{
    /// <summary>
    /// M4~M6 임시 정답자 UI (IMGUI).
    /// SignalReceivedChannel 구독 → 받은 신호 팝. 정답자 역할이면 입력창 + 제출 + 결과 플래시.
    /// </summary>
    public class GuesserUI : MonoBehaviour
    {
        [SerializeField] IntEventChannelSO m_signalReceivedChannel;
        [SerializeField] IntEventChannelSO m_guessResultChannel;

        int m_LastSignal;
        float m_PopTime = -10f;
        bool m_Received;

        string m_GuessText = "";
        int m_LastResult = -1;       // -1 none, 0 wrong, 1 correct
        float m_ResultTime = -10f;

        void OnEnable()
        {
            if (m_signalReceivedChannel != null)
            {
                m_signalReceivedChannel.OnRaised += OnSignal;
            }
            if (m_guessResultChannel != null)
            {
                m_guessResultChannel.OnRaised += OnGuessResult;
            }
        }

        void OnDisable()
        {
            if (m_signalReceivedChannel != null)
            {
                m_signalReceivedChannel.OnRaised -= OnSignal;
            }
            if (m_guessResultChannel != null)
            {
                m_guessResultChannel.OnRaised -= OnGuessResult;
            }
        }

        void OnSignal(int emojiIndex)
        {
            m_LastSignal = emojiIndex;
            m_PopTime = Time.time;
            m_Received = true;
        }

        void OnGuessResult(int correct)
        {
            m_LastResult = correct;
            m_ResultTime = Time.time;
        }

        void OnGUI()
        {
            // 받은 신호.
            GUILayout.BeginArea(new Rect(600, 340, 220, 70), GUI.skin.box);
            GUILayout.Label("GUESSER — Received");
            GUILayout.Label(m_Received
                ? $"emoji {m_LastSignal}   ({Time.time - m_PopTime:F1}s ago)"
                : "(none)");
            GUILayout.EndArea();

            // 정답 입력 — 정답자 역할만.
            var local = PlayerRole_Net.Local;
            if (local == null || local.Role.Value != PlayerRole.Guesser)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(600, 420, 220, 110), GUI.skin.box);
            GUILayout.Label("GUESSER — Guess");
            m_GuessText = GUILayout.TextField(m_GuessText);
            if (GUILayout.Button("Submit") && WordManager.Instance != null)
            {
                WordManager.Instance.SubmitGuessRpc(m_GuessText);
                m_GuessText = "";
            }
            if (m_LastResult >= 0 && Time.time - m_ResultTime < 2f)
            {
                GUILayout.Label(m_LastResult == 1 ? "정답!" : "오답");
            }
            GUILayout.EndArea();
        }
    }
}
