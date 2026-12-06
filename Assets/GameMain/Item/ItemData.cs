using System;
using UnityEngine;

namespace Monster
{
    public class ItemData
    {
        public int ItemId   { get; private set; }
        public int Count    { get; private set; }

        public ItemData(int itemId, int count)
        {
            if (itemId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(itemId));
            }

            ItemId  = itemId;
            Count   = Math.Max(0, count);
        }

        // 아이템 수량 증가
        public void AddCount(int count)
        {
            if (count <= 0)
            {
                return;
            }

            Count += count;
        }

        // 아이템 수량 감소
        public bool RemoveCount(int count)
        {
            if (count <= 0 || Count < count)
            {
                return false;
            }

            Count -= count;

            return true;
        }
    }
}