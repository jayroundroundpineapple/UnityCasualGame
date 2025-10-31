using UnityEngine;
#if UNITY_ANDROID
using Google.Play.Review;
#endif
using System.Collections;

namespace SDKManager
{
    public class GooglePlayReviewManager : MonoBehaviour
    {
        public static GooglePlayReviewManager Instance { get; private set; }
#if UNITY_ANDROID
        private ReviewManager _reviewManager;
        private PlayReviewInfo _playReviewInfo;
#endif
        private bool _isReviewInProgress = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
#if UNITY_ANDROID
            if (_reviewManager == null)
            {
                _reviewManager = new ReviewManager();
            }
#endif

        }

        /// <summary>
        /// GP评价弹窗接口
        /// </summary>
        public void TriggerInAppReview()
        {
            if (_isReviewInProgress)
            {
                Debug.LogWarning("评价流程已在进行中");
                return;
            }
#if UNITY_ANDROID
            if (_reviewManager == null)
            {
                Debug.LogWarning("ReviewManager 未初始化");
                return;
            }
            // 异步评价流程
            StartCoroutine(StartInAppReviewFlow());
#endif
        }
#if UNITY_ANDROID
        /// <summary>
        /// 评价流程（请求ReviewInfo然后启动评价弹窗）
        /// </summary>
        private IEnumerator StartInAppReviewFlow()
        {
            _isReviewInProgress = true;
            Debug.Log("开始执行应用内评价流程");
            var requestReviewOperation = _reviewManager.RequestReviewFlow();
            yield return requestReviewOperation; // 等待异步请求完成
            // 检查请求是否成功
            if (requestReviewOperation.Error != ReviewErrorCode.NoError)
            {
                Debug.LogError($"请求ReviewInfo失败，错误码：{requestReviewOperation.Error}");
                _isReviewInProgress = false;
                yield break;
            }
            // 请求成功，获取ReviewInfo对象
            _playReviewInfo = requestReviewOperation.GetResult();
            Debug.Log("获取 ReviewInfo 成功，准备启动评价弹窗");
            // 启动评价弹窗
            var launchReviewOperation = _reviewManager.LaunchReviewFlow(_playReviewInfo);
            yield return launchReviewOperation;
            // 等待弹窗流程完成 重置 ReviewInfo（使用后失效，下次得重新请求）
            _playReviewInfo = null;
            // 检查启动是否成功
            if (launchReviewOperation.Error != ReviewErrorCode.NoError)
            {
                Debug.LogError($"启动评价弹窗失败，错误码：{launchReviewOperation.Error}");
                _isReviewInProgress = false;
                yield break;
            }
            // 流程结束
            Debug.Log("评价流程已结束");
            _isReviewInProgress = false;
        }
#endif

        private void OnDestroy()
        {
#if UNITY_ANDROID
            _reviewManager = null;
#endif
        }
    }
}
