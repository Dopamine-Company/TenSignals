using Unity.Netcode;

namespace TenSignals
{
    /// <summary>
    /// 각 PlayerObject에 붙는 역할/팀. 서버가 씀, 전 클라가 읽음.
    /// 이 클라가 소유한 인스턴스는 Local로 캐시 → UI가 자기 역할만 본다.
    /// </summary>
    public class PlayerRole_Net : NetworkBehaviour
    {
        public static PlayerRole_Net Local { get; private set; }

        public readonly NetworkVariable<PlayerRole> Role = new(PlayerRole.None);
        public readonly NetworkVariable<int> TeamId = new(-1);

        public override void OnNetworkSpawn()
        {
            if (IsOwner)
            {
                Local = this;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Local == this)
            {
                Local = null;
            }
        }
    }
}
