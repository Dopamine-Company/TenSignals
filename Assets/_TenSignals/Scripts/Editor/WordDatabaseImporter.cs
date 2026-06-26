using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace TenSignals.EditorTools
{
    /// <summary>
    /// words_proto.json(// 주석 포함) → WordDatabase.asset 1회성 임포트.
    /// 메뉴: TenSignals/Import Words From Json. 런타임은 SO만 참조(빌드에 json/파서 안 들어감).
    /// </summary>
    public static class WordDatabaseImporter
    {
        const string k_JsonPath = "words_proto.json"; // 프로젝트 루트 (Assets 밖)
        const string k_AssetPath = "Assets/_TenSignals/Data/WordDatabase.asset";

        // json 키와 정확히 일치해야 함(소문자). difficulty는 문자열로 받아 enum 변환.
        [Serializable] class WordDto { public string id; public string word; public string[] allowed; public string difficulty; }
        [Serializable] class WordListDto { public WordDto[] words; }

        [MenuItem("TenSignals/Import Words From Json")]
        public static void Import()
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), k_JsonPath);
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[WordImporter] json 없음: {fullPath}");
                return;
            }

            string clean = StripComments(File.ReadAllText(fullPath));
            WordListDto dto = JsonUtility.FromJson<WordListDto>(clean);
            if (dto == null || dto.words == null || dto.words.Length == 0)
            {
                Debug.LogError("[WordImporter] 파싱 실패/빈 배열. json 형식·필드명(words) 확인.");
                return;
            }

            var entries = new WordEntry[dto.words.Length];
            for (int i = 0; i < dto.words.Length; i++)
            {
                var w = dto.words[i];
                entries[i] = new WordEntry
                {
                    Id = w.id,
                    Word = w.word,
                    Allowed = w.allowed,
                    Difficulty = ParseDifficulty(w.difficulty),
                };
            }

            var db = AssetDatabase.LoadAssetAtPath<WordDatabaseSO>(k_AssetPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<WordDatabaseSO>();
                AssetDatabase.CreateAsset(db, k_AssetPath);
            }
            db.Words = entries;

            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[WordImporter] {entries.Length}개 단어 임포트 완료 → {k_AssetPath}");
        }

        // "//" 부터 줄 끝까지 제거. 우리 json엔 문자열 안에 "//" 없음(URL 없음) → 안전.
        static string StripComments(string s) => Regex.Replace(s, "//.*", string.Empty);

        static Difficulty ParseDifficulty(string s) =>
            Enum.TryParse(s, true, out Difficulty d) ? d : Difficulty.Easy;
    }
}
