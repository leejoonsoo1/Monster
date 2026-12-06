using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityGameFramework.Runtime;


namespace Monster 
{
    public class ItemDatabase 
    {
        // Addressables에서 등록된 JSON 주소입니다.
        private const string mAssetName = "ItemInfo";

        // JSON 로딩 완료 이벤트입니다.
        public event Action mLoaded;

        // 현재 JSON 로딩 상태입니다.
        private bool mIsLoading = false;

        // 아이템 ID를 기준으로 정보를 저장합니다.
        private readonly Dictionary<int, ItemInfo> mItemInfos = new Dictionary<int, ItemInfo>();

        // 데이터베이스 초기화 완료 여부입니다.
        public bool mIsLoaded { get; private set; }

        // 등록된 아이템 개수를 반환합니다.
        public int Count
        {
            get { return mItemInfos.Count; }
        }

        public void Initialize()
        {
            // 중복 로딩 방지
            if (mIsLoaded == true || mIsLoading == true)
            {
                return;
            }

            mIsLoading = true;

            Log.Info("ItemDatabase : JSON 로딩 시작");

            // JSON 비동기 로딩
            AsyncOperationHandle<TextAsset> handle = Addressables.LoadAssetAsync<TextAsset>(mAssetName);

            // 완료 이벤트 등록
            handle.Completed += OnLoadCompleted;
        }

        // JSON 로딩 완료 함수
        private void OnLoadCompleted(AsyncOperationHandle<TextAsset> operation)
        {
            mIsLoading = false;

            try
            {
                // 로딩 성공 여부 확인
                if (operation.Status != AsyncOperationStatus.Succeeded || operation.Result == null)
                {
                    Log.Info($"ItemDatabase : JSON 로딩 실패 - {mAssetName}");

                    return;
                }

                // JSON 문자열 가져오기
                string jsonText = operation.Result.text;

                // JSON 데이터를 객체로 변환
                ItemInfoJson jsonData = JsonUtility.FromJson<ItemInfoJson>(jsonText);

                if (jsonData == null || jsonData.Items == null || jsonData.Items.Length == 0)
                {
                    Log.Error("ItemDatabase : 아이템 데이터가 없습니다.");

                    return;
                }

                mItemInfos.Clear();

                // 아이템 정보 등록
                for (int index = 0; index < jsonData.Items.Length; index++)
                {
                    ItemInfo itemInfo = jsonData.Items[index];

                    if (itemInfo == null)
                    {
                        continue;
                    }

                    // 잘못된 아이템 ID 확인
                    if (itemInfo.mItemId <= 0)
                    {
                        Log.Error("ItemDatabase : 잘못된 ItemId입니다.");

                        continue;
                    }

                    // 중복 아이템 ID 확인
                    if (mItemInfos.ContainsKey(itemInfo.mItemId) == true)
                    {
                        Log.Warning($"ItemDatabase : 중복된 ItemId = {itemInfo.mItemId}");

                        continue;
                    }

                    // 카테고리 유효성 확인
                    EItemCategoryType categoryType = ConvertCategoryType(itemInfo.mCategory);
                   
                    if (categoryType == EItemCategoryType.None)
                    {
                        Log.Warning($"ItemDatabase : 잘못된 Category = {itemInfo.mCategory}");

                        continue;
                    }

                    // 아이템 정보 저장
                    mItemInfos.Add(itemInfo.mItemId, itemInfo);

                    Log.Info($"ItemDatabase : {itemInfo.mItemId} - {itemInfo.mName}");
                    }

                    mIsLoaded = mItemInfos.Count > 0;

                    Log.Info($"ItemDatabase : 초기화 완료, 등록된 아이템 수 = {Count}");
            }
            catch (Exception exception)
            {
                mIsLoaded = false;

                mItemInfos.Clear();

                Log.Error($"ItemDatabase : JSON 처리 오류 - {exception}");
            }
            finally
            {
                // 완료 이벤트 해제
                operation.Completed -= OnLoadCompleted;

                // Addressables 핸들 반환
                if (operation.IsValid() == true)
                {
                    Addressables.Release(operation);
                }
            }

            // 데이터베이스 초기화 완료 전달
            if (mIsLoaded == true)
            {
                if (mLoaded != null)
                {
                    mLoaded.Invoke();
                }
            }
        }

        // 아이템 ID에 해당하는 정보를 반환합니다.
        public ItemInfo GetItemInfo(int itemId)
        {
            if (mIsLoaded != true)
            {
                Log.Warning("ItemDatabase : 초기화가 완료되지 않았습니다.");

                return null;
            }

            ItemInfo itemInfo;

            if (mItemInfos.TryGetValue(itemId, out itemInfo) == true)
            {
                return itemInfo;
            }

            return null;
        }

        // 아이템 ID에 해당하는 카테고리를 반환합니다.
        public EItemCategoryType GetItemCategoryType(int itemId)
        {
            ItemInfo itemInfo = GetItemInfo(itemId);

            if (itemInfo == null)
            {
                return EItemCategoryType.None;
            }

            return ConvertCategoryType(itemInfo.mCategory);
        }

        // 문자열 카테고리를 Enum으로 변환합니다.
        private EItemCategoryType ConvertCategoryType(string category)
        {
            EItemCategoryType categoryType;

            if (Enum.TryParse<EItemCategoryType>(category, true, out categoryType) == true)
            {
                if (Enum.IsDefined(typeof(EItemCategoryType), categoryType) == true)
                {
                    return categoryType;
                }
            }

            return EItemCategoryType.None;
        }
    }
}