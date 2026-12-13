using UnityEngine;

namespace MainSystem
{
    /// <summary>
    /// unityroom API接続用の認証情報およびボード設定を保持するScriptableObject
    /// 公開リポジトリへのHMACキー流出を防ぐため、生成した.assetファイルは.gitignoreで除外して運用する
    /// </summary>
    [CreateAssetMenu(fileName = "UnityroomSettings", menuName = "ORBICUBE/Unityroom Settings")]
    public class UnityroomSettings : ScriptableObject
    {
        [Tooltip("unityroom管理画面のAPIキー設定から取得したHMAC認証用キー（Base64形式）")]
        [SerializeField] private string hmacKey = string.Empty;

        [Tooltip("送信先のスコアボードID（unityroom管理画面のボード番号）")]
        [SerializeField] private int scoreboardId = 1;

        public string HmacKey => hmacKey;
        public int ScoreboardId => scoreboardId;
    }
}
