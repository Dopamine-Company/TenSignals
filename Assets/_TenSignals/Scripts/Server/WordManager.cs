using Unity.Netcode;
using UnityEngine;

namespace TenSignals
{
    /// <summary>
    /// 서버 권위 단어 출제 + 채점. 정답은 서버 메모리에만(NetVar/broadcast 금지 = anti-cheat).
    /// 표현자에겐 RpcTarget.Single로 단어, 그 외엔 RpcTarget.Not(표현자)로 마스크.
    /// 정답자 SubmitGuess → 서버 정규화 대조 → 점수 + 다음 단어.
    /// </summary>
    public class WordManager : NetworkBehaviour
    {
        public static WordManager Instance { get; private set; }

        [SerializeField] WordDatabaseSO m_Db;
        [SerializeField] IntEventChannelSO m_guessResultChannel;
        [SerializeField] GameConfigSO m_Config;

        // ★ 서버 메모리 전용 — 절대 네트워크로 보내지 않음.
        string m_Answer;
        string[] m_Allowed;

        public override void OnNetworkSpawn()
        {
            Instance = this; // 정답자(클라)가 SubmitGuessRpc 호출하려면 전원이 가져야 함.
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>서버: 단어 출제. 표현자에겐 단어, 정답자에겐 마스크.</summary>
        public void StartWord(int wordIndex, ulong expresserClientId)
        {
            if (!IsServer)
            {
                return;
            }

            WordEntry entry = m_Db.Get(wordIndex);
            m_Answer = entry.Word;
            m_Allowed = (entry.Allowed != null && entry.Allowed.Length > 0)
                ? entry.Allowed
                : new[] { entry.Word };

            ShowSecretWordRpc(m_Answer, RpcTarget.Single(expresserClientId, RpcTargetUse.Temp));
            WordMaskedRpc(m_Answer.Length, RpcTarget.Not(expresserClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void ShowSecretWordRpc(string word, RpcParams rpcParams) => WordDisplay.SetSecret(word);

        [Rpc(SendTo.SpecifiedInParams)]
        void WordMaskedRpc(int length, RpcParams rpcParams) => WordDisplay.SetMasked(length);

        // ── M6: 채점 ──

        [Rpc(SendTo.Server)]
        public void SubmitGuessRpc(string guess, RpcParams rpcParams = default)
        {
            if (GameStateNet.Instance == null || GameStateNet.Instance.CurrentPhase.Value != Phase.Playing)
            {
                return;
            }

            ulong sender = rpcParams.Receive.SenderClientId;
            // 표현자 제출 거부 (정답자만 채점 대상).
            if (RoleAssigner.Instance != null && sender == RoleAssigner.Instance.ExpresserClientId)
            {
                return;
            }
            if (m_Allowed == null)
            {
                return;
            }

            string norm = Normalize(guess);
            bool correct = false;
            for (int i = 0; i < m_Allowed.Length; i++)
            {
                if (Normalize(m_Allowed[i]) == norm)
                {
                    correct = true;
                    break;
                }
            }

            GuessResultRpc(correct ? 1 : 0);

            if (correct)
            {
                ScoreManager.Instance?.AddScore(0, 1); // Phase 0 = 단일 팀(0)
                AdvanceWord();
            }
        }

        /// <summary>서버: 다음 단어로 (DB 끝이면 멈춤 — 5단어/라운드 종료는 M7).</summary>
        void AdvanceWord()
        {
            int wordsPerRound = m_Config != null ? m_Config.WordsPerRound : 5;
            int next = GameStateNet.Instance.WordIndex.Value + 1;
            GameStateNet.Instance.WordIndex.Value = next;

            // 라운드 안 + DB 범위면 다음 단어 출제. 라운드 끝이면 출제 안 함 → PlayingState.Tick이 Result로.
            if (next < wordsPerRound && next < m_Db.Count)
            {
                ulong expresser = RoleAssigner.Instance != null ? RoleAssigner.Instance.ExpresserClientId : 0;
                StartWord(next, expresser);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void GuessResultRpc(int correct)
        {
            if (m_guessResultChannel != null)
            {
                m_guessResultChannel.Raise(correct);
            }
        }

        static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            return s.Trim().ToLowerInvariant().Replace(" ", string.Empty);
        }
    }
}
