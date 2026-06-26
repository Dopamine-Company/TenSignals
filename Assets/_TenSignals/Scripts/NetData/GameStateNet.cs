using Unity.Netcode;

namespace TenSignals
{
    /// <summary>
    /// 서버 권위 게임 상태(NetworkVariable). 서버만 쓰고 전 클라가 읽음.
    /// UI는 Instance를 통해 값/OnValueChanged 구독.
    /// </summary>
    public class GameStateNet : NetworkBehaviour
    {
        public static GameStateNet Instance { get; private set; }

        public readonly NetworkVariable<Phase> CurrentPhase = new(Phase.Lobby);
        public readonly NetworkVariable<int> Round = new();
        public readonly NetworkVariable<int> ScoreA = new();
        public readonly NetworkVariable<int> ScoreB = new();
        public readonly NetworkVariable<int> WordIndex = new();
        public readonly NetworkVariable<float> Timer = new();

        public override void OnNetworkSpawn()
        {
            Instance = this;
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
