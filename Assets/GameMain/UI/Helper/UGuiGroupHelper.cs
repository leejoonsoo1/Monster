using UnityEngine;
using UnityEngine.UI;
using UnityGameFramework.Runtime;

namespace Monster
{
    public class UGuiGroupHelper : UIGroupHelperBase
    {
        // UI Group의 Depth에 따라 Sorting Order를 일정 간격으로 배치하기 위한 값
        private const int DepthFactor = 1000;

        // 현재 UI Group의 Depth 저장
        private int mDepth = 0;

        // 현재 UI Group의 Canvas 참조
        private Canvas mCanvas;

        private void Awake()
        {
            // 현재 UI Group GameObject의 Canvas 컴포넌트 조회
            mCanvas = GetComponent<Canvas>();

            // Canvas가 없으면 현재 UI Group GameObject에 Canvas 추가
            if (mCanvas == null)
            {
                mCanvas = gameObject.AddComponent<Canvas>();
            }

            // 카메라와 관계없이 화면 위에 직접 UI를 출력하도록 설정
            mCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            // 각 UI Group이 별도의 Sorting Order를 사용하도록 설정
            mCanvas.overrideSorting = true;

            // 버튼 등 UI 입력 처리를 담당하는 GraphicRaycaster 조회
            GraphicRaycaster graphicRaycaster = GetComponent<GraphicRaycaster>();

            // GraphicRaycaster가 없으면 현재 UI Group GameObject에 추가
            if (graphicRaycaster == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        private void Start()
        {
            // Canvas가 있으면 현재 UI Group의 Depth에 맞춰 Sorting Order 설정
            if (mCanvas != null)
            {
                mCanvas.overrideSorting = true;
                mCanvas.sortingOrder = DepthFactor * mDepth;
            }

            // UI Group GameObject의 RectTransform 조회
            RectTransform rectTransform = transform as RectTransform;

            // RectTransform이 없으면 UI 크기를 설정할 수 없으므로 종료
            if (rectTransform == null)
            {
                return;
            }

            // UI Group이 부모 영역 전체를 사용하도록 Anchor를 Stretch로 설정
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;

            // 부모 RectTransform 기준으로 좌우 여백을 0으로 설정
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            // Scale을 기본값으로 설정
            rectTransform.localScale = Vector3.one;
        }

        public override void SetDepth(int depth)
        {
            // UGF에서 전달받은 UI Group Depth 저장
            mDepth = depth;

            // Canvas 생성 전에는 Sorting Order를 설정할 수 없으므로 종료
            if (mCanvas == null)
            {
                return;
            }

            // 이 Canvas에서 독립적인 Sorting Order 사용
            mCanvas.overrideSorting = true;

            // UI Group Depth를 실제 Canvas Sorting Order로 변환
            mCanvas.sortingOrder    = DepthFactor * depth;
        }
    }
}