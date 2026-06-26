using System;
using UnityEngine;

namespace TenSignals
{
    /// <summary>
    /// 제네릭 int 이벤트 채널 (LevelUpYourCode 패턴). 로직이 Raise, UI가 구독.
    /// Phase 0 용도: SignalReceived(slotIndex), GuessResult(0/1).
    /// </summary>
    [CreateAssetMenu(menuName = "TenSignals/Events/Int Channel", fileName = "IntEventChannel")]
    public class IntEventChannelSO : ScriptableObject
    {
        public event Action<int> OnRaised;

        public void Raise(int value) => OnRaised?.Invoke(value);
    }
}
