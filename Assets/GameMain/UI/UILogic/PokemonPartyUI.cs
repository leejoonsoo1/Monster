using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityGameFramework.Runtime;

namespace Monster
{
    public class PokemonPartyUI : UIFormLogic
    {
        // 개별 포켓몬 슬롯의 UI 구성 요소
        [System.Serializable]
        private class PartySlotView
        {
            public GameObject mRoot;
            public GameObject mSelected;

            public Image mPokemonIcon;

            public TMP_Text mNameLabel;
            public TMP_Text mLevelLabel;
            public TMP_Text mGenderLabel;
            public TMP_Text mHPLabel;

            public Image mHPFill;
        }

        // 포켓몬 도감 번호와 아이콘 연결
        [System.Serializable]
        private class PokemonIconData
        {
            public int mPokemonId;
            public Sprite mIcon;
        }

        // 소지 포켓몬 슬롯 6개
        [SerializeField]
        private PartySlotView[] mPartySlots     = new PartySlotView[PokemonPartyManager.MaxPartyCount];

        // 포켓몬별 아이콘 정보
        [SerializeField]
        private PokemonIconData[] mPokemonIcons = System.Array.Empty<PokemonIconData>();

        // 하단 안내 메시지
        [SerializeField]
        private TMP_Text mMessageLabel;

        private UIComponent mUIComponent;

        // 포케몬 슬롯의 열 개수
        private const int mColumnCount = 2;

        // 포켓몬 선택 방향
        private const int mMoveUp       = -mColumnCount;
        private const int mMoveDown     = mColumnCount;
        private const int mMoveLeft     = -1;
        private const int mMoveRight    = 1;

        // 현재 선택된 포켓몬 인덱스
        private int mSelectedPokemonIndex = -1;

        // 현재 표시할 소지 포켓몬 수
        private int mPartyCount = 0;

        // 포켓몬 파티 UI 초기화
        protected internal override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            mUIComponent = GameEntry.GetComponent<UIComponent>();

            // 포켓몬 선택 상태 초기화
            mSelectedPokemonIndex   = -1;
            mPartyCount             = 0;

            if (mMessageLabel != null)
            {
                mMessageLabel.text = "포켓몬을 선택하세요.";
            }

            RefreshParty();
        }

        // 포켓몬 파티 UI 입력 처리
        protected internal override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (Input.GetKeyDown(KeyCode.X) == true)
            {
                ClosePartyUI();

                return;
            }

            // 포켓몬 선택 입력 처리
            UpdatePokemonSelection();
        }

        private void UpdatePokemonSelection()
        {
            if (mPartyCount == 0 || mSelectedPokemonIndex < 0)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.UpArrow) == true)
            {
                ChangeSelectedPokemon(mMoveUp);
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) == true)
            {
                ChangeSelectedPokemon(mMoveDown);
            }
            else if (Input.GetKeyDown(KeyCode.LeftArrow) == true)
            {
                ChangeSelectedPokemon(mMoveLeft);
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) == true)
            {
                ChangeSelectedPokemon(mMoveRight);
            }
        }
        
        // 현재 선택된 포켓몬을 변경합니다.
        private void ChangeSelectedPoekmon(int direction)
        {
            if (mPartyCount == 0 || mSelectedPokemonIndex < 0)
            {
                return;
            }

            int currentColumn = mSelectedPokemonIndex % mColumnCount;

            // 왼쪽과 오른쪽 이동 시 다른 행으로 넘어가지 않도록 제한합니다.
            if (direction == mMoveLeft && currentColumn == 0)
            {
                return;
            }

            if (direction == mMoveRight && currentColumn == mColumnCount - 1)
            {
                return;
            }

            int nextIndex = mSelectedPokemonIndex + direction;

            // 소지하지 않은 포켓몬의 슬롯은 선택하지 않습니다.
            if (nextIndex < 0 || nextIndex >= mPartyCount)
            {
                return;
            }

            PartySlotView nextSlot = mPartySlots[nextIndex];

            if (nextSlot == null || nextSlot.mRoot == null)
            {
                return;
            }

            if (nextSlot.mRoot.activeSelf != true)
            {
                return;
            }

            mSelectedPokemonIndex = nextIndex;

            RefreshPokemonSelection();
        }

        // 현재 선택된 포켓몬의 선택 이미지를 갱신합니다.
        private void RefreshPokemonSelection()
        {
            for (int index = 0; index < mPartySlots.Length; index++)
            {
                PartySlotView slot = mPartySlots[index];

                if (slot == null || slot.mSelected == null)
                {
                    continue;
                }

                bool isSelected = index == mSelectedPokemonIndex && index < mPartyCount;

                slot.mSelected.SetActive(isSelected);
            }
        }
        
        // 플레이어의 소지 포켓몬 목록 갱신
        private void RefreshParty()
        {
            mPartyCount             = 0;
            mSelectedPokemonIndex   = -1;

            if (RPGGame.Instance == null)
            {
                return;
            }

            PokemonPartyManager partyManager = RPGGame.Instance.PokemonPartyManager;

            if (partyManager == null)
            {
                return;
            }

            mPartyCount = Mathf.Min(partyManager.Count, mPartySlots.Length);

            // 파티의 포켓몬 데이터를 각 슬롯에 전달
            for (int index = 0; index < mPartySlots.Length;index++)
            {
                PartySlotView slot = mPartySlots[index];

                if (slot == null)
                {
                    continue;
                }

                PokemonData pokemonData = partyManager.GetPokemon(index);

                RefreshPartySlot(slot, pokemonData);

                // 표시할 수 있는 첫 번째 포켓몬을 선택합니다.
                if (mSelectedPokemonIndex < 0 && pokemonData != null && slot.mRoot != null)
                {
                    mSelectedPokemonIndex = index;
                }
            }

            // 초기 포켓몬 선택 반영
            RefreshPokemonSelection();
        }

        // 개별 포켓몬 정보를 슬롯에 반영
        private void RefreshPartySlot(PartySlotView slot, PokemonData pokemonData)
        {
            // 소지 포켓몬이 없는 슬롯 숨김
            if (slot.mRoot != null)
            {
                slot.mRoot.SetActive(pokemonData != null);
            }

            if (pokemonData == null)
            {
                return;
            }

            // 포켓몬 이름과 레벨 표시
            if (slot.mNameLabel != null)
            {
                slot.mNameLabel.text = pokemonData.Name;
            }

            if (slot.mLevelLabel != null)
            {
                slot.mLevelLabel.text = pokemonData.Level.ToString();
            }

            // 현재 체력과 최대 체력 표시
            if (slot.mHPLabel != null)
            {
                slot.mHPLabel.text = $"{ pokemonData.CurrentHP}/{ pokemonData.MaxHP}";
            }
            
            // 최대 체력 대비 현재 체력 비율 반영
            if (slot.mHPFill != null)
            {
                float hpRatio = 0f;

                if (pokemonData.MaxHP > 0)
                {
                    hpRatio = (float)pokemonData.CurrentHP / pokemonData.MaxHP;
                }

                slot.mHPFill.fillAmount = Mathf.Clamp01(hpRatio);
            }

            // 포켓몬 도감 번호에 해당하는 아이콘 표시
            if (slot.mPokemonIcon != null)
            {
                Sprite pokemonIcon          = GetPokemonIcon(pokemonData.PokemonId);

                slot.mPokemonIcon.sprite    = pokemonIcon;

                slot.mPokemonIcon.enabled   = pokemonIcon != null;
            }

            // 성별 데이터 구현 전까지 성별 표시 숨김
            if (slot.mGenderLabel != null)
            {
                slot.mGenderLabel.gameObject.SetActive(false);
            }
        }

        // 포켓몬 도감 번호에 해당하는 아이콘 반환
        private Sprite GetPokemonIcon(int pokemonId)
        {
            foreach (PokemonIconData IconData in mPokemonIcons)
            {
                if (IconData == null)
                {
                    continue;
                }

                if (IconData.mPokemonId == pokemonId)
                {
                    return IconData.mIcon;
                }
            }

            return null;
        }

        // 포켓몬 파티 UI 닫기
        public void ClosePartyUI()
        {
            if (mUIComponent == null)
            {
                return;
            }

            mUIComponent.CloseUIForm(UIForm.SerialId);
        }

        // 포켓몬 파티 UI 종료 시 참조 초기화
        protected internal override void OnClose(bool isShutdown, object userData)
        {
            // 포켓몬 선택 상태 초기화
            mSelectedPokemonIndex   = -1;
            mPartyCount             = 0;

            RefreshPokemonSelection();

            mUIComponent = null;

            base.OnClose(isShutdown, userData);
        }
    }
}