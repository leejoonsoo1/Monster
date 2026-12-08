using TMPro;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Monster
{
    public class BagItemSlot : UIFormLogic
    {
        [SerializeField]
        private TMP_Text mItemName;

        [SerializeField]
        private TMP_Text mItemCount;

        private ItemInfo mItemInfo;
        private ItemData mItemData;

        private Transform mOriginalParent;

        // 슬롯을 열 때 전달받는 데이터입니다.
        public class OpenData
        {
            public ItemInfo ItemInfo;
            public ItemData ItemData;
            public Transform Parent;
        }

        // 아이템 정보를 전달받아 가방 목록에 배치합니다.
        protected internal override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            OpenData openData = userData as OpenData;

            if (openData == null)
            {
                Log.Error("BagItemSlot : OpenData가 없습니다.");

                return;
            }

            mItemInfo = openData.ItemInfo;
            mItemData = openData.ItemData;

            mOriginalParent = transform.parent;

            if (openData.Parent != null)
            {
                transform.SetParent(openData.Parent, false);
            }

            Refresh();
        }

        // 슬롯을 닫고 재사용할 수 있도록 초기화합니다.
        protected internal override void OnClose(bool isShutdown, object userData)
        {
            mItemInfo = null;
            mItemData = null;

            if (mItemName != null)
            {
                mItemName.text = string.Empty;
            }

            if (mItemCount != null)
            {
                mItemCount.text = string.Empty;
            }

            if (mOriginalParent != null)
            {
                transform.SetParent(mOriginalParent, false);
            }

            mOriginalParent = null;

            base.OnClose(isShutdown, userData);
        }

        // 아이템 이름 및 소지 수량을 UI에 반영합니다.
        public void Refresh()
        {
            if (mItemInfo == null || mItemData == null)
            {
                return;
            }

            if (mItemName != null)
            {
                mItemName.text = mItemInfo.mName;
            }

            if (mItemCount != null)
            {
                mItemCount.text = $"x{mItemData.Count}";
            }
        }
    }
}