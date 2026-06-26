using Unity.Netcode;
using UnityEngine;

namespace TenSignals
{
    /// <summary>
    /// 신호 릴레이. 표현자가 FireSignalRpc(서버) → 서버가 역할·페이즈 검증 →
    /// BroadcastSignalRpc(전원)로 신호 인덱스 전파 → 각 클라가 SignalReceivedChannel.Raise.
    /// (M5에서 슬롯 인덱스를 팔레트의 EmojiIndex로 치환.)
    /// </summary>
    public class SignalRelay : NetworkBehaviour
    {
        public static SignalRelay Instance { get; private set; }

        [SerializeField] IntEventChannelSO m_signalReceivedChannel;

        const int k_SlotCount = 10;

        public override void OnNetworkSpawn()
        {
            Instance = this; // 표현자(클라/호스트)가 FireSignalRpc 호출하려면 전원이 가져야 함.
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        [Rpc(SendTo.Server)]
        public void FireSignalRpc(int slotIndex, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;

            // 서버 검증: Playing 페이즈 + 발신자가 현재 표현자 + 슬롯 범위.
            if (GameStateNet.Instance == null || GameStateNet.Instance.CurrentPhase.Value != Phase.Playing)
            {
                Debug.LogWarning("[SignalRelay] reject: not Playing");
                return;
            }
            if (RoleAssigner.Instance == null || sender != RoleAssigner.Instance.ExpresserClientId)
            {
                Debug.LogWarning($"[SignalRelay] reject: sender {sender} != expresser {RoleAssigner.Instance?.ExpresserClientId}");
                return;
            }
            if (slotIndex < 0 || slotIndex >= k_SlotCount)
            {
                return;
            }

            // M5: 슬롯 인덱스 → 팔레트의 EmojiIndex로 치환해 전파.
            int emojiIndex = PaletteNet.Instance != null
                ? PaletteNet.Instance.GetEmojiIndex(slotIndex)
                : slotIndex;
            BroadcastSignalRpc(emojiIndex);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BroadcastSignalRpc(int emojiIndex)
        {
            if (m_signalReceivedChannel != null)
            {
                m_signalReceivedChannel.Raise(emojiIndex);
            }
        }
    }
}
