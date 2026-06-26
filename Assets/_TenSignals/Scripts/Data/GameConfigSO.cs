using UnityEngine;

namespace TenSignals
{
    /// <summary>타이머/룰 설정. M7에서 상태 타이머가 이 값을 사용.</summary>
    [CreateAssetMenu(menuName = "TenSignals/Game Config", fileName = "GameConfig")]
    public class GameConfigSO : ScriptableObject
    {
        public float MeetingSeconds = 30f;
        public float PlaySeconds = 300f;
        public int WordsPerRound = 5;
    }
}
