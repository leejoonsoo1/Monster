using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Monster
{
    public class BagUI : UIFormLogic
    {
        // 카테고리 이름을 표시하는 텍스트
        [SerializeField] private TMP_Text mCategoryLabel;

        // 선택된 아이템의 설명을 표시하는 텍스트
        [SerializeField] private TMP_Text mItemDescriptionLabel;

        // 도구부터 중요한 물건까지 카테고리 순서대로 연결한 포켓 이미지
        [SerializeField] private GameObject[] mCategoryPages = System.Array.Empty<GameObject>();

        // 아이템 슬롯을 배치할 부모 오브젝트
        [SerializeField] private RectTransform mItemList;

        private UIComponent mUIComponent;

        // 아이템 선택 방향
        private const int mPreviousCategory = -1;
        private const int mNextCategory     = 1;

        // 아이템 선택 방향
        private const int mPreviousItem = -1;
        private const int mNextItem     = 1;

        // 아이템 슬롯의 리소스 및 UI Group 정보
        private const string mBagItemSlotAssetName = "BagItemSlot";
        private const string mBagItemSlotGroupName = "Menu";

        // 현재 선택된 가방 카테고리
        private EItemCategoryType mCurrentCategoryType = EItemCategoryType.Items;

        // 현재 선택된 아이템 인덱스
        private int mSelectedItemIndex = -1;

        // 가방 목록에 한 번에 표시할 행 수와 첫 번째 아이템 인덱스
        private const int mVisibleRowCount = 6;
        private int mFirstVisibleItemIndex = 0;

        // UGF에서 생성한 아이템 슬롯 관리
        private readonly List<int> mItemSlotSerialIds = new List<int>();

        private bool mIsItemListPending     = false;
        private bool mIsSlotOrderPending    = false;

        // 가방 UI를 열 때 호출
        protected internal override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            mUIComponent = GameEntry.GetComponent<UIComponent>();

            // 기본 카테고리 초기화
            mCurrentCategoryType = EItemCategoryType.Items;

            // 아이템 선택 상태 초기화
            mSelectedItemIndex = -1;

            // 카테고리 UI 초기화
            RefreshCategory();

            // 현재 카테고리의 아이템 목록 출력
            RefreshItemList();

            Log.Info("BagUI : OnOpen");
        }

        // 가방 UI 입력 처리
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

            // 데이터베이스 로딩 완료 후 목록 갱신
            if (mIsItemListPending == true)
            {
                RefreshItemList();
            }

            // 슬롯 로딩이 완료되면 표시 순서 정렬
            if (mIsSlotOrderPending == true)
            {
                SortItemSlots();
            }

            // 아이템 선택 입력 처리
            UpdateItemSelection();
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

        // 아이템 선택 방향키 입력 처리
        private void UpdateItemSelection()
        {
            // 아이템 목록과 슬롯의 로딩 완료 후 입력 처리
            if (mIsItemListPending == true || mIsSlotOrderPending == true)
            {
                return;
            }

            if (mSelectedItemIndex < 0)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.UpArrow) == true)
            {
                ChangeSelectedItem(mPreviousItem);
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) == true)
            {
                ChangeSelectedItem(mNextItem);
            }
        }

        // 현재 선택된 아이템 변경
        private void ChangeSelectedItem(int direction)
        {
            if (mItemSlotSerialIds.Count == 0)
            {
                return;
            }

            int nextIndex   = mSelectedItemIndex + direction;
            int firstIndex  = 0;
            int lastIndex   = mItemSlotSerialIds.Count - 1;

            // 아이템 목록의 선택 범위 제한
            if (nextIndex < firstIndex)
            {
                nextIndex = firstIndex;
            }
            else if (nextIndex > lastIndex)
            {
                nextIndex = lastIndex;
            }

            if (mSelectedItemIndex == nextIndex)
            {
                return;
            }

            mSelectedItemIndex = nextIndex;

            RefreshItemSelection();
        }

        // 선택된 아이템이 보이도록 목록과 커서 갱신
        private void RefreshItemSelection()
        {
            if (mUIComponent == null)
            {
                return;
            }

            // 선택 위치가 목록 위나 아래를 벗어나면 표시 범위 이동
            if (mSelectedItemIndex < mFirstVisibleItemIndex)
            {
                mFirstVisibleItemIndex = Mathf.Max(0, mSelectedItemIndex);
            }
            else if (mSelectedItemIndex >= mFirstVisibleItemIndex + mVisibleRowCount)
            {
                mFirstVisibleItemIndex = mSelectedItemIndex - mVisibleRowCount + 1;
            }

            for (int index = 0; index < mItemSlotSerialIds.Count; index++)
            {
                int serialId = mItemSlotSerialIds[index];

                // UGF에서 관리하는 UIForm 조회
                UIForm uiForm = mUIComponent.GetUIForm(serialId);


                if (uiForm == null)
                {
                    continue;
                }

                // 아이템 슬롯의 UI 로직 조회
                BagItemSlot itemSlot = uiForm.Logic as BagItemSlot;

                if (itemSlot == null)
                {
                    continue;
                }

                itemSlot.SetRow(index - mFirstVisibleItemIndex, mVisibleRowCount);

                // 아이템 선택 상태를 커서에 반영
                itemSlot.SetSelected(index == mSelectedItemIndex);
            }

            // 선택된 아이템의 설명 갱신
            RefreshItemDescription();
        }

        // 현재 선택된 아이템 슬롯 반환
        private BagItemSlot GetSelectedItemSlot()
        {
            if (mUIComponent == null)
            {
                return null;
            }

            if (mSelectedItemIndex < 0 || mSelectedItemIndex >= mItemSlotSerialIds.Count)
            {
                return null;
            }

            int serialId = mItemSlotSerialIds[mSelectedItemIndex];

            UIForm uiForm = mUIComponent.GetUIForm(serialId);

            if (uiForm == null)
            {
                return null;
            }

            BagItemSlot itemSlot = uiForm.Logic as BagItemSlot;

            return itemSlot;
        }

        // 선택된 아이템의 설명 갱신
        private void RefreshItemDescription()
        {
            if (mItemDescriptionLabel == null)
            {
                return;
            }

            BagItemSlot itemSlot = GetSelectedItemSlot();

            // 선택된 아이템이 없으면 설명 초기화
            if (itemSlot == null || itemSlot.ItemInfo == null)
            {
                mItemDescriptionLabel.text = string.Empty;

                return;
            }

            // 아이템 원본 데이터에서 설명 조회
            mItemDescriptionLabel.text = itemSlot.ItemInfo.mDescription;
        }

        // 비동기 로딩이 끝난 슬롯을 아이템 순서대로 정렬
        private void SortItemSlots()
        {
            if (mUIComponent == null)
            {
                mIsSlotOrderPending = false;

                return;
            }

            // 모든 아이템 슬롯의 로딩 완료 대기
            foreach (int serialId in mItemSlotSerialIds)
            {
                if (mUIComponent.IsLoadingUIForm(serialId) == true)
                {
                    return;
                }
            }

            // 생성에 실패한 아이템 슬롯의 SerialId 제거
            for (int index = mItemSlotSerialIds.Count - 1; index >= 0; index--)
            {
                int serialId = mItemSlotSerialIds[index];

                if (mUIComponent.HasUIForm(serialId) != true)
                {
                    mItemSlotSerialIds.RemoveAt(index);
                }
            }

            // 아이템 슬롯의 표시 순서 정렬
            foreach (int serialId in mItemSlotSerialIds)
            {
                UIForm uiForm = mUIComponent.GetUIForm(serialId);

                if (uiForm != null)
                {
                    uiForm.transform.SetAsLastSibling();
                }
            }

            mIsSlotOrderPending = false;

            // 첫 번째 아이템을 기본 선택 상태로 설정
            if (mItemSlotSerialIds.Count > 0)
            {
                mSelectedItemIndex = 0;
            }
            else
            {
                mSelectedItemIndex = -1;
            }

            RefreshItemSelection();
        }

        // 카테고리 변경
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

            // 변경된 카테고리의 아이템 목록 출력
            RefreshItemList();

            Log.Info($"BagUI : Category = {mCurrentCategoryType}");
        }

        // 카테고리 UI 갱신
        private void RefreshCategory()
        {
            // None을 제외한 첫 카테고리인 도구는 배열의 0번에 위치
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

        // 현재 카테고리의 소지 아이템 목록 출력
        private void RefreshItemList()
        {
            mIsItemListPending = false;

            if (mUIComponent == null || mItemList == null)
            {
                Log.Error("BagUI : 아이템 목록 참조가 없습니다.");

                return;
            }

            RPGGame game = RPGGame.Instance;

            if (game == null || game.BagManager == null || game.ItemDatabase == null)
            {
                mIsItemListPending = true;

                return;
            }

            // 데이터베이스 로딩이 완료될 때까지 대기
            if (game.ItemDatabase.mIsLoaded != true)
            {
                mIsItemListPending = true;

                return;
            }

            // 이전 카테고리의 아이템 슬롯 제거
            ClearItemSlots();

            BagManager bagManager       = game.BagManager;

            ItemDatabase itemDatabase   = game.ItemDatabase;

            // 현재 카테고리에 해당하는 소지 아이템 조회
            List<ItemData> items = bagManager.GetItemByCategory(mCurrentCategoryType);

            foreach (ItemData itemData in items)
            {
                ItemInfo itemInfo = itemDatabase.GetItemInfo(itemData.ItemId);

                if (itemInfo == null)
                {
                    continue;
                }

                OpenItemSlot(itemInfo, itemData);
            }

            mIsSlotOrderPending = mItemSlotSerialIds.Count > 0;
        }

        // UGF를 통해 개별 아이템 슬롯 생성
        private void OpenItemSlot(ItemInfo itemInfo, ItemData itemData)
        {
            if (mUIComponent == null || mItemList == null || itemInfo == null || itemData == null)
            {
                return;
            }

            // BagItemSlot의 OnOpen으로 전달할 데이터
            BagItemSlot.OpenData openData = new BagItemSlot.OpenData();

            openData.ItemInfo   = itemInfo;
            openData.ItemData   = itemData;
            openData.Parent     = mItemList;

            int serialId = mUIComponent.OpenUIForm(mBagItemSlotAssetName, mBagItemSlotGroupName, 0, false, openData);

            // 카테고리 변경 및 가방 종료 시 사용
            mItemSlotSerialIds.Add(serialId);
        }

        // 현재 생성된 아이템 슬롯 닫기
        private void ClearItemSlots()
        {
            mIsSlotOrderPending = false;

            // 아이템 선택 상태 초기화
            mSelectedItemIndex = -1;

            // 기존 아이템 설명 초기화
            RefreshItemDescription();

            if (mUIComponent != null)
            {
                foreach (int serialId in mItemSlotSerialIds)
                {
                    // 로딩 중인 슬롯도 함께 종료
                    if (mUIComponent.HasUIForm(serialId) == true || mUIComponent.IsLoadingUIForm(serialId) == true)
                    {
                        mUIComponent.CloseUIForm(serialId);
                    }
                }
            }

            mItemSlotSerialIds.Clear();
        }

        // 가방 UI 닫기
        private void CloseBag()
        {
            if (mUIComponent == null)
            {
                return;
            }

            mUIComponent.CloseUIForm(UIForm.SerialId);
        }

        // 가방 UI를 닫을 때 호출
        protected internal override void OnClose(bool isShutdown, object userData)
        {
            // 가방에 종속된 아이템 슬롯 종료
            if (isShutdown != true)
            {
                ClearItemSlots();
            }

            mItemSlotSerialIds.Clear();

            mIsItemListPending  = false;
            mIsSlotOrderPending = false;

            // 가방 종료 시 아이템 선택 상태 초기화
            mSelectedItemIndex  = -1;
            mUIComponent        = null;

            base.OnClose(isShutdown, userData);

            Log.Info("BagUI : OnClose");
        }
    }
}
