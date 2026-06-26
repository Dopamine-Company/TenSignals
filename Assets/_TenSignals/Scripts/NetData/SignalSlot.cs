using System;
using Unity.Collections;
using Unity.Netcode;

namespace TenSignals
{
    /// <summary>
    /// 팔레트 슬롯 1개. Phase 0 = Emoji 인덱스만. 네트워크엔 인덱스만 전송(스프라이트는 M8).
    /// NetworkList 원소 → INetworkSerializable + IEquatable 둘 다 필수, string 대신 FixedString.
    /// </summary>
    public struct SignalSlot : INetworkSerializable, IEquatable<SignalSlot>
    {
        public byte Type;                 // 0 = Emoji (Phase 0)
        public int EmojiIndex;            // 표시할 이모지/도형 인덱스 (-1 = 빈 슬롯)
        public FixedString64Bytes Value;  // 선택 라벨(forward-compat), Phase 0 미사용

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Type);
            serializer.SerializeValue(ref EmojiIndex);
            serializer.SerializeValue(ref Value);
        }

        public bool Equals(SignalSlot other) =>
            Type == other.Type && EmojiIndex == other.EmojiIndex && Value.Equals(other.Value);
    }
}
