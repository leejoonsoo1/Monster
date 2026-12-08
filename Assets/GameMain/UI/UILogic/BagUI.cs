using TMPro;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Monster
{
    public class BagUI : UIFormLogic
    {
        // 카테고리 이름을 표시하는 텍스트
        [SerializeField] private TMP_Text mCategoryLabel;

        // 도구부터 중요한 물건까지 카테고리 순서대로 연결한 포켓 이미지입니다.
        [SerializeField] private GameObject[] mCategoryPages = System.Array.Empty<GameObject>();

        private UIComponent mUIComponent;

        private const int mPreviousCategory = -1;
        private const int mNextCategory     = 1;

        // 현재 선택된 가방 카테고리
        private EItemCategoryType mCurrentCategoryType = EItemCategoryType.Items;

        // 가방 UI가 열릴 때 호출합니다.
        protected internal override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            mUIComponent = GameEntry.GetComponent<UIComponent>();

            // 기본 카테고리 초기화
            mCurrentCategoryType = EItemCategoryType.Items;

            // 카테고리 UI 초기화
            RefreshCategory();

            Log.Info("BagUI : OnOpen");
        }

        // 가방 UI 입력을 처리합니다.
        protected internal override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);
            
            if (Input.GetKeyDown(KeyCode.X) == true)
            {
                CloseBag();
                return;
            }

            // 카테고리 입력 처리
            UpdateCategory();
        }

        // 카테고리 방향키 입력 처리
        private void UpdateCategory()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) == true)
            {
                ChangeCategory(mPreviousCategory);
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) == true)
            {
                ChangeCategory(mNextCategory);
            }
        }

        // 카테고리를 변경합니다.
        private void ChangeCategory(int direction)
        {
            int nextCategory    = (int)mCurrentCategoryType + direction;

            int firstCategory   = (int)EItemCategoryType.Items;
            int lastCategory    = (int)EItemCategoryType.KeyItems;

            // 첫 번째 카테고리 이전으로 이동
            if (nextCategory < firstCategory)
            {
                nextCategory = lastCategory;
            }
            // 마지막 카테고리 이후로 이동
            else if (nextCategory > lastCategory)
            {
                nextCategory = firstCategory;
            }

            mCurrentCategoryType = (EItemCategoryType)nextCategory;
            
            RefreshCategory();

            Log.Info($"BagUI : Category = {mCurrentCategoryType}");
        }

        // 카테고리 UI를 갱신합니다.
        private void RefreshCategory()
        {
            // None을 제외한 첫 카테고리인 도구가 배열의 0번입니다.
            int selectedIndex = (int)mCurrentCategoryType - (int)EItemCategoryType.Items;
            for (int i = 0; i < mCategoryPages.Length; i++)
            {
                if (mCategoryPages[i] != null)
                {
                    mCategoryPages[i].SetActive(i == selectedIndex);
                }
            }

            if (mCategoryLabel == null)
            {
                return;
            }

            switch (mCurrentCategoryType)
            {
                case EItemCategoryType.Items:
                    mCategoryLabel.text = "도구";
                    break;

                case EItemCategoryType.Medicine:
                    mCategoryLabel.text = "회복약";
                    break;

                case EItemCategoryType.Pokeballs:
                    mCategoryLabel.text = "몬스터볼";
                    break;

                case EItemCategoryType.Machines:
                    mCategoryLabel.text = "기술머신";
                    break;

                case EItemCategoryType.Berries:
                    mCategoryLabel.text = "나무열매";
                    break;

                case EItemCategoryType.KeyItems:
                    mCategoryLabel.text = "중요한 물건";
                    break;

                default:
                    mCategoryLabel.text = string.Empty;
                    break;
            }
        }

        // 가방 UI를 닫습니다.
        private void CloseBag()
        {
            if (mUIComponent == null)
            {
                return;
            }

            mUIComponent.CloseUIForm(UIForm.SerialId);
        }

        // 가방 UI가 닫힐 때 호출합니다.
        protected internal override void OnClose(bool isShutdown, object userData)
        {
            base.OnClose(isShutdown, userData);

            Log.Info("BagUI : OnClose");
        }
    }
}
