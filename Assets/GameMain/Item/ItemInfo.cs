using System;
using UnityEngine;

namespace Monster
{
    [Serializable]

    public class ItemInfo
    { 
        public int      mItemId;         // 아이템 ID
        public string   mName;           // 아이템 이름
        public string   mCategory;       // 아이템 카테고리
        public string   mDescription;    // 아이템 설명
        
        public string   mPrice;          // 아이템 가격
        public int      mEffectValue;    // 최대 스택 수량

        public bool     mCanStack;     // 스택 가능 여부
        public bool     mCanUse;       // 사용 가능 여부
        public bool     mCanSell;      // 판매 가능 여부
    }

    // JSON 최상위 배열을 읽기 위한 클래스입니다.
    [Serializable]
    public class ItemInfoJson
    {
        public ItemInfo[] Items;
    }
}