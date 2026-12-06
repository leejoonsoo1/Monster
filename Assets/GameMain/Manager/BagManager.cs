using System.Collections.Generic;
using UnityEngine;

namespace Monster
{
    public class BagManager
    {
        // 아이템 원본 데이터베이스
        private readonly ItemDatabase mItemDatabase;

        // 플레이어가 소지하고 있는 아이템
        private readonly Dictionary<int, ItemData> mItems = new Dictionary<int, ItemData>();
        
        // 소지하고 있는 아이템 종류의 개수
        public int Count
        {
            get { return mItems.Count; }
        }

        public BagManager(ItemDatabase itemDatabase)
        {
            mItemDatabase = itemDatabase;
        }

        // 아이템을 획득합니다.
        public bool AddItem(int itemId, int count)
        {
            if (itemId <= 0 || count <= 0)
            {
                return false;
            }

            ItemData itemData;

            // 이미 소지하고 있는 아이템이면 수량 증가
            if (mItems.TryGetValue(itemId, out itemData) == true)
            {
                // 정수 오버플로 방지
                if (itemData.Count > int.MaxValue - count)
                {
                    return false;
                }

                itemData.AddCount(count);
            }
            else
            {
                // 처음 획득한 아이템이면 새로 등록
                itemData = new ItemData(itemId, count);

                mItems.Add(itemId, itemData);
            }

            return true;
        }

        // 아이템 제거합니다.
        public bool RemoveItem(int itemId, int count)
        {
            if (itemId <= 0 || count <= 0)
            {
                return false;
            }

            ItemData itemData;

            if (mItems.TryGetValue(itemId, out itemData) != true)
            {
                return false;
            }

            // 소지 수량이 0이면 가방에서 제거
            if (itemData.Count == 0)
            {
                mItems.Remove(itemId);
            }

            return true;
        }

        // 특정 아이템의 소지 수량 반환
        public int GetItemCount(int itemId)
        {
            ItemData itemData;

            if (mItems.TryGetValue(itemId, out itemData) == true)
            {
                return itemData.Count;
            }

            return 0;
        }

        // 특정 아이템의 소지 여부 확인
        public bool HasItem(int itemId)
        {
            return GetItemCount(itemId) > 0;
        }

        // 카테고리에 해당하는 소지 아이템 목록 반환
        public List<ItemData> GetItemByCategory(EItemCategoryType categoryType)
        {
            List<ItemData> items = new List<ItemData>();

            if (mItemDatabase == null || categoryType == EItemCategoryType.None)
            {
                return items;
            }

            foreach (ItemData itemData in mItems.Values)
            {
                EItemCategoryType itemCategoryType = mItemDatabase.GetItemCategoryType(itemData.ItemId);

                if (itemCategoryType == categoryType)
                {
                    // 외부에서 원본 소지 수량을 변경하지 못하도록 복사
                    items.Add(new ItemData(itemData.ItemId, itemData.Count));
                }
            }

            // 아이템 ID 기준으로 정렬
            items.Sort(CompareItemId);

            return items;
        }

        // 아이템 ID 오름차순 비교
        private int CompareItemId(ItemData left, ItemData right)
        {
            return left.ItemId.CompareTo(right.ItemId);
        }

        // 전체 소지 아이템 초기화
        public void Clear()
        {
            mItems.Clear();
        }
    }
}