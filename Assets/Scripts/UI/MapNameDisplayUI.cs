using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace UI
{
    /// <summary>
    /// 맵 진입 시 맵 이름을 화면 중앙에 표시하는 UI
    /// </summary>
    public class MapNameDisplayUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject displayPanel;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private TextMeshProUGUI mapNameText;
        
        [Header("Display Settings")]
        [SerializeField] private float displayDuration = 3f; // 표시 시간 (초)
        [SerializeField] private float fadeInDuration = 0.5f; // 페이드 인 시간
        [SerializeField] private float fadeOutDuration = 0.5f; // 페이드 아웃 시간
        [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.8f); // 검은색 배경
        
        [Header("Animation")]
        [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        private CanvasGroup canvasGroup;
        private Coroutine displayCoroutine;
        
        private void Awake()
        {
            // CanvasGroup 추가 또는 가져오기
            if (displayPanel != null)
            {
                canvasGroup = displayPanel.GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = displayPanel.AddComponent<CanvasGroup>();
                }
            }
            
            // 초기 상태: 비활성화
            if (displayPanel != null)
            {
                displayPanel.SetActive(false);
            }
            
            // 배경 색상 설정
            if (backgroundImage != null)
            {
                backgroundImage.color = backgroundColor;
            }
        }
        
        /// <summary>
        /// 맵 이름을 표시합니다
        /// </summary>
        /// <param name="mapName">표시할 맵 이름</param>
        public void ShowMapName(string mapName)
        {
            if (displayPanel == null || mapNameText == null)
            {
                Debug.LogWarning("[MapNameDisplayUI] Display panel or text is not assigned!");
                return;
            }
            
            // 기존 코루틴이 실행 중이면 중지
            if (displayCoroutine != null)
            {
                StopCoroutine(displayCoroutine);
            }
            
            // 맵 이름 설정
            mapNameText.text = mapName;
            
            // 코루틴 시작
            displayCoroutine = StartCoroutine(ShowMapNameCoroutine());
        }
        
        private IEnumerator ShowMapNameCoroutine()
        {
            // 패널 활성화
            displayPanel.SetActive(true);
            
            // 페이드 인
            yield return StartCoroutine(FadeIn());
            
            // 일정 시간 대기
            yield return new WaitForSeconds(displayDuration);
            
            // 페이드 아웃
            yield return StartCoroutine(FadeOut());
            
            // 패널 비활성화
            displayPanel.SetActive(false);
            
            displayCoroutine = null;
        }
        
        private IEnumerator FadeIn()
        {
            if (canvasGroup == null) yield break;
            
            float elapsed = 0f;
            canvasGroup.alpha = 0f;
            
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / fadeInDuration;
                float curveValue = fadeCurve.Evaluate(t);
                canvasGroup.alpha = curveValue;
                yield return null;
            }
            
            canvasGroup.alpha = 1f;
        }
        
        private IEnumerator FadeOut()
        {
            if (canvasGroup == null) yield break;
            
            float elapsed = 0f;
            float startAlpha = canvasGroup.alpha;
            
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / fadeOutDuration;
                float curveValue = fadeCurve.Evaluate(t);
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, curveValue);
                yield return null;
            }
            
            canvasGroup.alpha = 0f;
        }
        
        /// <summary>
        /// 강제로 UI를 숨깁니다
        /// </summary>
        public void Hide()
        {
            if (displayCoroutine != null)
            {
                StopCoroutine(displayCoroutine);
                displayCoroutine = null;
            }
            
            if (displayPanel != null)
            {
                displayPanel.SetActive(false);
            }
            
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
        }
    }
}

