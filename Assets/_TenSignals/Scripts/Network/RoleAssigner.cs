using System.Collections.Generic;
using Unity.Netcode;

namespace TenSignals
{
    /// <summary>
    /// 서버 전용: 접속 순서대로 역할 배정. Phase 0 = idx0 Expresser, idx1 Guesser (단일 팀).
    /// PlayingState 진입 시 호출. Phase 1에서 2팀/Opponent로 확장.
    /// </summary>
    public class RoleAssigner : NetworkBehaviour
    {
        public static RoleAssigner Instance { get; private set; }

        /// <summary>현재 표현자의 ClientId (AssignRoles에서 세팅). WordManager 출제에 사용.</summary>
        public ulong ExpresserClientId { get; private set; }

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

        /// <summary>접속 순서대로 역할 배정 (서버만).</summary>
        public void AssignRoles()
        {
            if (!IsServer)
            {
                return;
            }

            var nm = NetworkManager.Singleton;
            IReadOnlyList<ulong> ids = nm.ConnectedClientsIds;

            for (int i = 0; i < ids.Count; i++)
            {
                var player = nm.ConnectedClients[ids[i]].PlayerObject;
                if (player == null)
                {
                    continue;
                }
                var role = player.GetComponent<PlayerRole_Net>();
                if (role == null)
                {
                    continue;
                }

                if (i == 0)
                {
                    role.Role.Value = PlayerRole.Expresser;
                    ExpresserClientId = ids[i];
                }
                else
                {
                    role.Role.Value = PlayerRole.Guesser;
                }
                role.TeamId.Value = 0; // Phase 0 = 단일 팀
            }
        }
    }
}
