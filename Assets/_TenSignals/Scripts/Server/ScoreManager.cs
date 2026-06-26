using Unity.Netcode;

namespace TenSignals
{
    /// <summary>서버 권위 점수. GameStateNet의 ScoreA/ScoreB에 가산.</summary>
    public class ScoreManager : NetworkBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                Instance = this;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>서버: 팀 점수 가산 (0=A, 그 외=B).</summary>
        public void AddScore(int teamId, int amount)
        {
            if (!IsServer || GameStateNet.Instance == null)
            {
                return;
            }
            if (teamId == 0)
            {
                GameStateNet.Instance.ScoreA.Value += amount;
            }
            else
            {
                GameStateNet.Instance.ScoreB.Value += amount;
            }
        }
    }
}
