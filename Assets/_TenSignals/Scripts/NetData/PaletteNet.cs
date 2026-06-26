using Unity.Netcode;

namespace TenSignals
{
    /// <summary>
    /// 팀 팔레트 10슬롯 (NetworkList). 회의에서 구성 → 플레이에서 그 팔레트로 발동.
    /// Phase 0 = 단일 팀 1개 팔레트. 서버가 Meeting 페이즈 검증 후 SetSlot.
    /// </summary>
    public class PaletteNet : NetworkBehaviour
    {
        public static PaletteNet Instance { get; private set; }

        public const int SlotCount = 10;

        public NetworkList<SignalSlot> Slots;

        void Awake()
        {
            // ★ NetworkList는 Awake/필드초기화에서 생성 (OnNetworkSpawn 아님).
            Slots = new NetworkList<SignalSlot>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer && Slots.Count == 0)
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    Slots.Add(new SignalSlot { Type = 0, EmojiIndex = -1 });
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>슬롯의 EmojiIndex 조회 (-1 = 빈 슬롯).</summary>
        public int GetEmojiIndex(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= Slots.Count)
            {
                return -1;
            }
            return Slots[slotIndex].EmojiIndex;
        }

        [Rpc(SendTo.Server)]
        public void SetSlotRpc(int slotIndex, int emojiIndex, RpcParams rpcParams = default)
        {
            // 회의 페이즈에서만 편집 가능.
            if (GameStateNet.Instance == null || GameStateNet.Instance.CurrentPhase.Value != Phase.Meeting)
            {
                return;
            }
            if (slotIndex < 0 || slotIndex >= Slots.Count)
            {
                return;
            }
            Slots[slotIndex] = new SignalSlot { Type = 0, EmojiIndex = emojiIndex };
        }
    }
}
