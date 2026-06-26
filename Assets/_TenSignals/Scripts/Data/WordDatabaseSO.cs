using UnityEngine;

namespace TenSignals
{
    /// <summary>단어 DB. Editor 임포터(TenSignals/Import Words From Json)가 채움.</summary>
    [CreateAssetMenu(menuName = "TenSignals/Word Database", fileName = "WordDatabase")]
    public class WordDatabaseSO : ScriptableObject
    {
        public WordEntry[] Words;

        public int Count => Words != null ? Words.Length : 0;

        public WordEntry Get(int index) => Words[index];
    }
}
