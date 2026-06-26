using System;

namespace TenSignals
{
    public enum Difficulty { Easy, Normal, Hard }

    /// <summary>단어 1개. WordDatabaseSO가 배열로 보유. words_proto.json에서 임포트.</summary>
    [Serializable]
    public class WordEntry
    {
        public string Id;
        public string Word;
        public string[] Allowed;   // 허용 정답(유사답 포함). 채점은 M6.
        public Difficulty Difficulty;
    }
}
