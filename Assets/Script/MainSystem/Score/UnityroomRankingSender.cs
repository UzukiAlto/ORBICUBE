using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game;
using UnityEngine;
using Unityroom.Client;

namespace MainSystem
{
    /// <summary>
    /// ゲームオーバー時に到達ステージ数をunityroomのスコアランキングへ送信するクラス
    /// </summary>
    public class UnityroomRankingSender : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        private const string ResourcesSettingsPath = "UnityroomSettings";
#endif

        [SerializeField] private GameManager gameManager;

        [Tooltip("未指定の場合は Resources/UnityroomSettings を自動で読み込む")]
        [SerializeField] private UnityroomSettings settings;

        [Tooltip("通信タイムアウト時間（秒）")]
        [SerializeField] private float timeoutSeconds = 10f;

        private UnityroomClient client;
        private bool isSending = false;

        private void Awake()
        {
            InitializeClient();
        }

        private void OnEnable()
        {
            if (gameManager == null)
            {
                return;
            }

            gameManager.OnGameOver += HandleGameOver;
        }

        private void OnDisable()
        {
            if (gameManager == null)
            {
                return;
            }

            gameManager.OnGameOver -= HandleGameOver;
        }

        private void OnDestroy()
        {
            client?.Dispose();
            client = null;
        }

        private void InitializeClient()
        {
            // unityroomのAPIエンドポイントはWebGL公開環境上の相対パスで通信するため、WebGL本番ビルド時のみ初期化する
#if UNITY_WEBGL && !UNITY_EDITOR
            if (settings == null)
            {
                settings = Resources.Load<UnityroomSettings>(ResourcesSettingsPath);
            }

            if (settings == null)
            {
                Debug.LogWarning("[UnityroomRankingSender] UnityroomSettings が未設定のため、ランキング送信は無効です。");
                return;
            }

            string trimmedKey = settings.HmacKey != null ? settings.HmacKey.Trim() : string.Empty;
            if (string.IsNullOrEmpty(trimmedKey))
            {
                Debug.LogWarning("[UnityroomRankingSender] HMACキーが未設定のため、ランキング送信は無効です。");
                return;
            }

            try
            {
                client = new UnityroomClient
                {
                    HmacKey = trimmedKey,
                    Timeout = TimeSpan.FromSeconds(timeoutSeconds)
                };
            }
            catch (FormatException ex)
            {
                // Base64形式でない不正なキーが設定されていた場合でもゲーム進行を止めないため
                Debug.LogError($"[UnityroomRankingSender] HMACキーの形式が不正です: {ex.Message}");
                client = null;
            }
#endif
        }

        private void HandleGameOver()
        {
            SendScore(GameState.currentStage);
        }

        /// <summary>
        /// 指定したスコアをunityroomのランキングへ非同期送信する
        /// </summary>
        public void SendScore(float score)
        {
            if (client == null || settings == null)
            {
                return;
            }

            // 同時実行数の上限超過や二重送信によるレート制限エラーを防ぐため
            if (isSending)
            {
                return;
            }

            SendScoreAsync(score, this.GetCancellationTokenOnDestroy()).Forget();
        }

        private async UniTaskVoid SendScoreAsync(float score, CancellationToken cancellationToken)
        {
            isSending = true;

            try
            {
                SendScoreRequest request = new SendScoreRequest
                {
                    ScoreboardId = settings.ScoreboardId,
                    Score = score
                };

                SendScoreResponse response = await client.Scoreboards.SendAsync(request, cancellationToken);
                if (response != null && response.ScoreUpdated)
                {
                    Debug.Log($"[UnityroomRankingSender] ハイスコアを更新しました: {score}");
                }
            }
            catch (OperationCanceledException)
            {
                // オブジェクト破棄時などの正常なキャンセルではエラーログを出さないため
            }
            catch (TimeoutException ex)
            {
                Debug.LogWarning($"[UnityroomRankingSender] スコア送信がタイムアウトしました: {ex.Message}");
            }
            catch (UnityroomApiException ex)
            {
                Debug.LogError($"[UnityroomRankingSender] unityroom APIエラー (Code: {ex.ErrorCode}, Type: {ex.ErrorType}): {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UnityroomRankingSender] スコア送信中に予期しないエラーが発生しました: {ex.Message}");
            }
            finally
            {
                isSending = false;
            }
        }
    }
}
