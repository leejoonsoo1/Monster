using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityGameFramework.Runtime;

namespace Monster
{
    public class BattleUI : UIFormLogic
    {
        private const float mWidth = 1440f;
        private const float mHeight = 1080f;

        // C키 입력이 없을 때의 메시지 표시 시간
        private const float mMessageDuration = 5f;

        [SerializeField] private Transform mEnemyStatusRoot;
        [SerializeField] private Transform mPlayerStatusRoot;
        [SerializeField] private Transform mBottomRoot;
        [SerializeField] private Transform mFightMenu;

        // 기본 전투 명령 안내 라벨
        [SerializeField] private TMP_Text mCommandLabel;

        [SerializeField] private Sprite[] mFightCursorSprites;

        // 기술 버튼 이미지와 라벨 저장
        private readonly Image[] mSkillImages = new Image[4];
        private readonly TMP_Text[] mSkillLabels = new TMP_Text[4];
        private readonly Dictionary<string, Sprite> mFightCursorByName = new Dictionary<string, Sprite>();
        private IReadOnlyList<PokemonSkillInfo> mFightSkills;
        private int mSelectedSkillIndex = -1;

        // 전투 메시지 배경 및 텍스트
        [SerializeField] private Transform  mMessagePanel;
        [SerializeField] private TMP_Text   mMessageLabel;

        [SerializeField] private RectTransform mEnemyStatus1;
        [SerializeField] private RectTransform mEnemyStatus2;
        [SerializeField] private RectTransform mPlayerStatus1;
        [SerializeField] private RectTransform mPlayerStatus2;

        // 싱글 배틀에 참가한 상대와 아군 포켓몬의 상태창
        [SerializeField] private PokemonStatusView mEnemyStatusView = new PokemonStatusView();
        [SerializeField] private PokemonStatusView mPlayerStatusView = new PokemonStatusView();

        [SerializeField] private Sprite mFightNormalSprite;
        [SerializeField] private Sprite mBagNormalSprite;
        [SerializeField] private Sprite mPokemonNormalSprite;
        [SerializeField] private Sprite mRunNormalSprite;

        [SerializeField] private Sprite mFightSelectedSprite;
        [SerializeField] private Sprite mBagSelectedSprite;
        [SerializeField] private Sprite mPokemonSelectedSprite;
        [SerializeField] private Sprite mRunSelectedSprite;

        // BattleUI에서 버튼 상태 직접 관리
        private Image[] mButtonImages;
        private Sprite[] mNormalSprites;
        private Sprite[] mSelectedSprites;

        // 메시지 출력 상태
        private bool mIsIntroPlaying        = false;
        private int mIntroMessageIndex      = 0;
        private float mIntroElapsedSeconds  = 0f;
        private string mIntroPlayerName;

        // 도망 메시지 출력 상태
        private bool mIsEscapePlaying = false;

        // 도망 메시지 경과 시간
        private float mEscapeElapsedSeconds = 0f;

        // 도망 메시지 출력이 끝날 때까지 배틀 진행 보류
        internal bool IsEscapePlaying => mIsEscapePlaying;

        private MyProcedureBattle mBattleProcedure;

        // 가방 UI 에셋 및 그룹 이름
        private const string mBagUIAssetName = "BagUI";
        private const string mBagUIGroupName = "Menu";
        private const int mBagButtonIndex = 1;

        // 가방 UI의 SerialId
        private int mBagUISerialId      = 0;
        private int mSelectedIndex      = 0;
        private bool mIsFightMenuOpen   = false;

        // 포켓몬 파티 UI 리소스 정보
        private const string mPokemonPartyUIAssetName = "PokemonPartyUI";
        private const string mPokemonPartyUIGroupName = "Menu";

        private const int mPokemonPartyButtonIndex = 2;

        // 포켓몬 파티 UI의 SerialId
        private int mPokemonPartyUISerialId = 0;

        // 전투 메시지 순차 저장
        private readonly Queue<string> mBattleMessages = new Queue<string>();
        // 전투 메시지 경과 시간
        private float mBattleMessageElapsedSeconds = 0f;
        // 메시지가 표시된 프레임
        private int mBattleMessageFrame = -1;
        // 전투 메시지 출력 상태
        internal bool IsBattleMessagePlaying { get; private set; }

        // 전투 시작 메시지 출력 여부
        internal bool IsIntroPlaying { get { return mIsIntroPlaying; } }

        protected internal override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            Log.Info("BattleUI : Open");

            RectTransform rootRect = transform as RectTransform;

            if (rootRect != null)
            {
                // 백그라운드와 같은 너비로 상단 중앙에 배치해 좌우 끝 정렬
                rootRect.anchorMin          = new Vector2(0.5f, 1f);
                rootRect.anchorMax          = new Vector2(0.5f, 1f);
                rootRect.pivot              = new Vector2(0.5f, 1f);
                rootRect.anchoredPosition   = Vector2.zero;
                rootRect.sizeDelta          = new Vector2(mWidth, mHeight);
                rootRect.localScale         = Vector3.one;
            }
            else
            {
                RectTransform parentRect = transform.parent as RectTransform;

                if (parentRect != null)
                {
                    float centerX           = (0.5f - parentRect.pivot.x) * parentRect.rect.width;
                    float topY              = (1f - parentRect.pivot.y) * parentRect.rect.height;
                    transform.localPosition = new Vector3(centerX, topY, 0f);
                }
                else
                {
                    Log.Warning("BattleUI : 부모 RectTransform을 찾지 못했습니다.");
                }

                transform.localScale = Vector3.one;
            }

            SetUIRect(mEnemyStatusRoot,     new Vector2(0f, 1f),    new Vector2(0f, 1f),    new Vector2(0f, -80f),  new Vector2(600f, 160f),    new Vector2(-mWidth * 0.5f, -80f));
            SetUIRect(mPlayerStatusRoot,    new Vector2(1f, 0f),    new Vector2(1f, 0f),    new Vector2(0f, 300f),  new Vector2(600f, 180f),    new Vector2(mWidth * 0.5f, -mHeight + 300f));
            SetUIRect(mBottomRoot,          new Vector2(0.5f, 1f),  new Vector2(0.5f, 1f),  new Vector2(0f, -810f), new Vector2(1440f, 270f),   new Vector2(0f, -810f));

            // FightMenu에 SetUIRect() 호출
            if (mFightMenu == null)
            {
                mFightMenu = transform.Find("FIghtMenu");

                if (mFightMenu == null)
                {
                    mFightMenu = transform.Find("FightMenu");
                }
            }

            SetUIRect(mFightMenu, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -810f), new Vector2(1440f, 270f), new Vector2(0f, -810f));
            SetFightMenuVisible(false);

            // 기술 버튼과 이름 라벨 위치 설정
            InitializeSkillButtons();

            // 상대 체력바의 왼쪽 끝을 백그라운드 왼쪽 가장자리에 정렬
            SetUIRect(mEnemyStatus1, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(400f, 120f), new Vector2(0f, -80f));

            // 아군 체력바를 25% 확대하고 오른쪽 끝을 백그라운드 오른쪽 가장자리에 정렬
            SetUIRect(mPlayerStatus1, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(500f, 150f), new Vector2(0f, 90f));

            SetUIVisible(mEnemyStatus1, true);
            //SetStatusVisible(mEnemyStatus2,     false);
            SetUIVisible(mPlayerStatus1, true);
            //SetStatusVisible(mPlayerStatus2,    false);

            // Inspector 연결이 없으면 부모 Root에서 2번 상태창 검색
            Transform enemyStatus2  = mEnemyStatus2;
            Transform playerStatus2 = mPlayerStatus2;

            if (enemyStatus2 == null && mEnemyStatusRoot != null)
            {
                enemyStatus2 = mEnemyStatusRoot.Find("EnemyStatus2");
            }

            if (playerStatus2 == null && mPlayerStatusRoot != null)
            {
                playerStatus2 = mPlayerStatusRoot.Find("PlayerStatus2");
            }

            // 싱글 배틀에서 2번 상태창 비활성화
            SetUIVisible(enemyStatus2, false);
            SetUIVisible(playerStatus2, false);


            // 하단 버튼의 기본 Sprite와 선택 Sprite 초기화
            InitializeButtons();

            // 기본 전투 명령 안내 라벨 초기화
            InitializeCommandLabel();

            // 현재 BattleProcedure 조회
            mBattleProcedure = GameEntry.GetComponent<ProcedureComponent>().CurrentProcedure as MyProcedureBattle;

            if (mBattleProcedure == null)
            {
                Log.Error("BattleUI : ProcedureComponent가 없습니다.");
            }

            // 전투 시작 안내 우선 출력
            BeginBattleIntro(userData);

            Log.Info("BattleUI : Single Battle UI 활성화 완료");
        }

        // BattleBottomUI의 방향키 입력 처리 통합
        protected internal override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            // 전투 시작 메시지 우선 처리
            if (mIsIntroPlaying == true)
            {
                UpdateBattleIntro(realElapseSeconds);

                return;
            }

            // 도망 메시지 표시 중 명령 메뉴 입력 차단
            if (mIsEscapePlaying)
            {
                UpdateBattleEscape(realElapseSeconds);

                return;
            }

            // 전투 메시지 출력 중 메뉴 입력 차단
            if (IsBattleMessagePlaying == true)
            {
                UpdateBattleMessage(realElapseSeconds);

                return;
            }

            // 전투 명령 입력 가능 여부 확인
            if (mBattleProcedure == null || mBattleProcedure.CanAcceptBattleInput != true)
            {
                return;
            }

            // 가방이 열려 있으면 전투 입력 차단
            if (IsBagUIOpen() == true || IsPokemonPartyUIOpen() == true)
            {
                return;
            }

            if (mButtonImages == null)
            {
                return;
            }

            // FightMenu가 열려 있으면 기본 메뉴의 방향키 입력 무시
            if (mIsFightMenuOpen == true)
            {
                UpdateFightMenu();

                // 기존 CommandMenu의 입력 처리 생략
                return;
            }

            // 턴 종료 후 명령 입력이 가능해지면 기본 메뉴 다시 표시
            SetUIVisible(mBottomRoot, true);

            UpdateCommandMenu();
        }

        // '무엇을 할까?' 라벨 위치와 내용 설정
        private void InitializeCommandLabel()
        {
            if (mBottomRoot == null)
            {
                Log.Warning("BattleUI : BottomUI가 없습니다.");

                return;
            }

            if (mCommandLabel == null)
            {
                Transform labelTransform = mBottomRoot.Find("CommandLabel");

                if (labelTransform != null)
                {
                    mCommandLabel = labelTransform.GetComponent<TMP_Text>();
                }
            }

            if (mCommandLabel == null)
            {
                Log.Warning("BattleUI : BottomUI/CommandLabel을 찾지 못했습니다.");

                return;
            }

            SetUIRect(mCommandLabel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-470f, 0f), new Vector2(420f, 150f), new Vector2(-470f, 0f));

            mCommandLabel.alignment = TextAlignmentOptions.MidlineLeft;

            mCommandLabel.text = "무엇을 할까?";
        }

        // 기술 버튼 4개와 라벨 위치 초기화
        private void InitializeSkillButtons()
        {
            if (mFightMenu == null)
            {
                Log.Error("BattleUI : FightMenu가 없습니다.");

                return;
            }

            // 기술 버튼 배치 좌표
            Vector2[] positions =
            {
                new Vector2(-445f, 65f),
                new Vector2(75f, 65f),
                new Vector2(-445f, -65f),
                new Vector2(75f, -65f)
            };

            // 기술 버튼 크기
            Vector2 buttonSize = new Vector2(490f, 110f);

            // 기술 이름 라벨 크기
            Vector2 labelSize = new Vector2(450f, 90f);

            // 타입 테이블이 반환하는 이름으로 스프라이트를 조회할 수 있도록 사전 구성
            mFightCursorByName.Clear();

            if (mFightCursorSprites != null)
            {
                foreach (Sprite sprite in mFightCursorSprites)
                {
                    if (sprite != null)
                    {
                        mFightCursorByName[sprite.name] = sprite;
                    }
                }
            }

            for (int index = 0; index < positions.Length; index++)
            {
                mSkillImages[index] = null;
                mSkillLabels[index] = null;

                // 이름으로 SkillButton0~3 검색
                Transform skillButton = mFightMenu.Find($"SkillButton{index}");

                if (skillButton == null)
                {
                    Log.Warning($"BattleUI : SkillButton{index}가 없습니다.");

                    continue;
                }

                // 기술 버튼 위치 설정
                SetUIRect(skillButton, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), positions[index], buttonSize, positions[index]);

                // 기술 버튼의 Image 컴포넌트 확인
                Image skillImage = skillButton.GetComponent<Image>();
                mSkillImages[index] = skillImage;

                if (skillImage == null)
                {
                    Log.Warning($"BattleUI : SkillButton{index}에 Image가 없습니다.");
                }
                else
                {
                    // 원본 Sprite 색상 유지
                    skillImage.color = Color.white;

                }

                // 자식 SkillName 라벨 검색
                Transform skillName = skillButton.Find("SkillName");

                if (skillName == null)
                {
                    Log.Warning($"BattleUI : SkillButton{index}/SkillName이 없습니다.");

                    continue;
                }

                // 기술 이름 라벨 위치 설정
                SetUIRect(skillName, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, labelSize, Vector2.zero);

                TMP_Text skillText = skillName.GetComponent<TMP_Text>();

                if (skillText == null)
                {
                    Log.Warning($"BattleUI : SkillButton{index}/SkillName에 TMP_Text가 없습니다.");

                    continue;
                }

                // 텍스트 중앙 정렬 및 크기 설정
                skillText.alignment = TextAlignmentOptions.Center;

                skillText.enableAutoSizing  = true;
                skillText.fontSizeMin       = 28f;
                skillText.fontSizeMax       = 48f;

                skillText.color = Color.black;

                mSkillLabels[index] = skillText;
            }
        }

        // 빈칸을 건너뛰고 첫 번째 기술 선택
        private void ResetFightSelection()
        {
            mSelectedSkillIndex = -1;
            for (int index = 0; index < mSkillImages.Length; index++)
            {
                if (GetFightSkill(index) != null)
                {
                    mSelectedSkillIndex = index;
                    break;
                }
            }

            RefreshSkillButtons();
        }

        private PokemonSkillInfo GetFightSkill(int index)
        {
            if (mFightSkills == null || index < 0 || index >= mSkillImages.Length || index >= mFightSkills.Count)
            {
                return null;
            }

            return mFightSkills[index];
        }

        // 기술 이름 표시 및 타입과 선택 상태에 맞는 버튼 이미지 적용
        private void RefreshSkillButtons()
        {
            for (int index = 0; index < mSkillImages.Length; index++)
            {
                Image image = mSkillImages[index];
                if (image == null)
                {
                    continue;
                }

                PokemonSkillInfo skill = GetFightSkill(index);
                SetUIVisible(image.transform, skill != null);
                if (skill == null)
                {
                    continue;
                }

                bool isSelected = index == mSelectedSkillIndex;
                string spriteName = PokemonTypeCursorTable.GetSpriteName(skill.Type, isSelected);
                Sprite sprite;
                if (spriteName == null || !mFightCursorByName.TryGetValue(spriteName, out sprite))
                {
                    // 해당 타입의 이미지가 없으면 일반 타입 이미지 사용
                    mFightCursorByName.TryGetValue(PokemonTypeCursorTable.GetSpriteName("Normal", isSelected), out sprite);
                }

                image.sprite = sprite;
                if (mSkillLabels[index] != null)
                {
                    mSkillLabels[index].text = skill.Name;
                }
            }
        }

        // 포켓몬 정보 조회 후 전투 시작 메시지 출력
        private void BeginBattleIntro(object userData)
        {
            mIsIntroPlaying = false;
            mIntroMessageIndex = 0;
            mIntroElapsedSeconds = 0f;
            mIntroPlayerName = null;

            // Inspector 연결이 없으면 오브젝트 이름으로 검색
            if (mMessagePanel == null)
            {
                mMessagePanel = transform.Find("overlay_message");
            }

            if (mMessagePanel != null &&
                mMessageLabel == null)
            {
                mMessageLabel = mMessagePanel.GetComponentInChildren<TMP_Text>(true);
            }

            if (mMessagePanel == null || mMessageLabel == null)
            {
                Log.Error("BattleUI : overlay_message 또는 MessageLabel이 없습니다.");

                return;
            }

            SetUIVisible(mMessagePanel, false);

            // MyProcedureBattle에서 전달한 적 포켓몬 번호
            if ((userData is int) != true)
            {
                Log.Error("BattleUI : 적 포켓몬 ID가 전달되지 않았습니다.");

                return;
            }

            int enemyPokemonId = (int)userData;

            RPGGame game = RPGGame.Instance;

            if (game == null || game.PokemonDatabase == null || game.PokemonPartyManager == null || game.PokemonPartyManager.Count == 0)
            {
                Log.Error("BattleUI : 포켓몬 데이터베이스 또는 파티 정보가 없습니다.");

                return;
            }

            // 도감 번호로 적 포켓몬 정보 조회
            PokemonInfo enemyPokemon = game.PokemonDatabase.GetPokemonInfo(enemyPokemonId);

            // 현재 파티의 첫 번째 포켓몬 조회
            PokemonData playerPokemon = game.PokemonPartyManager.GetPokemon(0);

            if (enemyPokemon == null || playerPokemon == null)
            {
                Log.Error("BattleUI : 출전 포켓몬 정보를 찾지 못했습니다.");

                return;
            }

            // 아군 포켓몬 이름 저장
            mIntroPlayerName        = playerPokemon.Name;

            mIntroMessageIndex      = 0;
            mIntroElapsedSeconds    = 0f;
            mIsIntroPlaying         = true;

            // 포켓몬 이름의 마지막 한글 음절에 받침이 있으면 조사 '이' 사용
            string enemyName = enemyPokemon.Name;
            string subjectParticle = "가";
            if (!string.IsNullOrEmpty(enemyName))
            {
                char lastCharacter = enemyName[enemyName.Length - 1];
                if (lastCharacter >= '가' && lastCharacter <= '힣' && (lastCharacter - '가') % 28 != 0)
                {
                    subjectParticle = "이";
                }
            }

            // 첫 번째 메시지 출력
            ShowBattleMessage($"야생의 {enemyName}{subjectParticle} 출현하였다!");

            Log.Info($"BattleUI : {mMessageLabel.text}");
        }

        // C키 입력 또는 5초 경과 시 다음 메시지로 이동
        private void UpdateBattleIntro(float realElapseSeconds)
        {
            if (mIsIntroPlaying != true)
            {
                return;
            }

            mIntroElapsedSeconds += realElapseSeconds;

            bool isConfirmPressed = Input.GetKeyDown(KeyCode.C);

            // C키 입력이 없고 5초가 지나지 않았으면 현재 메시지 유지
            if (isConfirmPressed != true && mIntroElapsedSeconds < mMessageDuration)
            {
                return;
            }

            mIntroElapsedSeconds = 0f;
            mIntroMessageIndex++;

            // 두 번째 메시지
            if (mIntroMessageIndex == 1)
            {
                mMessageLabel.text = $"가랏! {mIntroPlayerName}!";

                Log.Info($"BattleUI : 가랏! {mIntroPlayerName}!");

                return;
            }

            CompleteBattleIntro();
        }

        // 메시지를 닫고 기존 전투 메뉴로 전환
        private void CompleteBattleIntro()
        {
            mIsIntroPlaying         = false;
            mIntroMessageIndex      = 0;
            mIntroElapsedSeconds    = 0f;
            mIntroPlayerName        = null;

            // 메시지 UI 숨기기
            SetUIVisible(mMessagePanel, false);

            // FightMenu를 숨기고 기존 BottomUI 표시
            SetFightMenuVisible(false);

            Log.Info("BattleUI : 전투 시작 메시지 완료");
        }

        // <summary>
        // 명령 메뉴를 숨기고 기존 메시지 창에 대사 표시
        // </summary>
        private void ShowBattleMessage(string message)
        {
            SetFightMenuVisible(false);
            SetUIVisible(mBottomRoot, false);
            mMessageLabel.text = message;
            SetUIVisible(mMessagePanel, true);
        }

        // <summary>
        // 도망 명령 확인 시 성공 메시지 우선 표시
        // </summary>
        private void BeginBattleEscape()
        {
            if (mBattleProcedure == null)
            {
                Log.Warning("BattleUI : MyProcedureBattle을 찾을 수 없습니다.");

                return;
            }

            // 메시지 창이 없어도 도망 명령 처리
            if (mMessagePanel == null || mMessageLabel == null)
            {
                Log.Warning("BattleUI : 도망 메시지 창을 찾을 수 없습니다.");
                mBattleProcedure.FinishBattle();

                return;
            }

            mEscapeElapsedSeconds = 0f;
            mIsEscapePlaying = true;
            ShowBattleMessage("무사히 도망쳤다!");
        }

        // <summary>
        // C키를 다시 누르거나 5초가 지나면 전투 종료
        // </summary>
        private void UpdateBattleEscape(float realElapseSeconds)
        {
            mEscapeElapsedSeconds += realElapseSeconds;

            if (!Input.GetKeyDown(KeyCode.C) && mEscapeElapsedSeconds < mMessageDuration)
            {
                return;
            }

            // 배틀 화면이 닫힐 때까지 메시지 창 표시 유지
            mBattleProcedure.FinishBattle();
        }

        // FightMenu 입력 처리
        private void UpdateFightMenu()
        {
            // X키 입력 시 기술 선택 메뉴를 닫고 기본 명령 메뉴로 복귀
            if (Input.GetKeyDown(KeyCode.X) == true)
            {
                SetFightMenuVisible(false);

                return;
            }

            if (mSelectedSkillIndex < 0)
            {
                return;
            }

            // C키 입력 시 선택한 기술 확정
            if (Input.GetKeyDown(KeyCode.C) == true)
            {
                PokemonSkillInfo selectedSkill = GetFightSkill(mSelectedSkillIndex);

                if (selectedSkill == null || selectedSkill.CurrentPP <= 0)
                {
                    return;
                }

                if (mBattleProcedure == null)
                {
                    return;
                }

                mBattleProcedure.SelectPlayerSkill(selectedSkill);

                return;
            }

            // 방향키 이동 시 같은 행 또는 같은 열의 기술만 선택
            int nextIndex = mSelectedSkillIndex;

            if (Input.GetKeyDown(KeyCode.LeftArrow) && nextIndex % 2 == 1)
            {
                nextIndex--;
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) && nextIndex % 2 == 0)
            {
                nextIndex++;
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                nextIndex -= 2;
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow))
            {
                nextIndex += 2;
            }

            if (nextIndex != mSelectedSkillIndex && GetFightSkill(nextIndex) != null)
            {
                mSelectedSkillIndex = nextIndex;
                RefreshSkillButtons();
            }
        }

        // 가방 UI 열기
        private void OpenBagUI()
        {
            // 전투 명령을 선택할 수 있을 때만 클릭 또는 C키로 가방 열기
            if (mBattleProcedure == null || mBattleProcedure.CanAcceptBattleInput != true ||
                mIsIntroPlaying == true || mIsEscapePlaying == true || IsBattleMessagePlaying == true || mIsFightMenuOpen == true)
            {
                return;
            }

            // X키로 가방을 닫는 프레임의 클릭도 무시
            if (Input.GetKeyDown(KeyCode.X) == true || IsBagUIOpen() == true || IsPokemonPartyUIOpen() == true)
            {
                return;
            }

            UIComponent uiComponent = GameEntry.GetComponent<UIComponent>();

            if (uiComponent == null)
            {
                Log.Error("UIComponent를 찾을 수 없습니다.");

                return;
            }

            // Menu UI Group 등록 여부 확인
            if (uiComponent.HasUIGroup(mBagUIGroupName) != true)
            {
                Log.Error("Menu UI Group을 찾을 수 없습니다.");

                return;
            }

            // 마우스로 가방을 열어도 가방 버튼의 선택 표시 유지
            SelectCommand(mBagButtonIndex);
            mBagUISerialId = uiComponent.OpenUIForm(mBagUIAssetName, mBagUIGroupName, 0, false, null);

            Log.Info($"BagUI Open : SerialId = {mBagUISerialId}");
        }

        // 가방 UI 활성화 및 로딩 상태 확인
        private bool IsBagUIOpen()
        {
            if (mBagUISerialId <= 0)
            {
                return false;
            }

            UIComponent uiComponent = GameEntry.GetComponent<UIComponent>();

            if (uiComponent == null)
            {
                return false;
            }

            // 가방 UI 로딩 상태 확인
            if (uiComponent.IsLoadingUIForm(mBagUISerialId) == true)
            {
                return true;   
            }

            // 가방 UI 활성화 상태 확인
            if (uiComponent.HasUIForm(mBagUISerialId) == true)
            {
                return true;
            }

            mBagUISerialId = 0;

            return false;
        }

        // 가방 UI 종료 처리
        private void CloseBagUI()
        {
            if (mBagUISerialId <= 0)
            {
                return;
            }

            UIComponent uiComponent = GameEntry.GetComponent<UIComponent>();

            if (uiComponent != null)
            {
                if (uiComponent.HasUIForm(mBagUISerialId) == true || 
                    uiComponent.IsLoadingUIForm(mBagUISerialId) == true)
                {
                    uiComponent.CloseUIForm(mBagUISerialId);
                }
            }

            mBagUISerialId = 0;
        }

        // 포켓몬 파티 UI 활성화 및 로딩 상태 확인
        private bool IsPokemonPartyUIOpen()
        {
            if (mPokemonPartyUISerialId <= 0)
            {
                return false;
            }

            UIComponent uiComponent = GameEntry.GetComponent<UIComponent>();

            if (uiComponent == null)
            {
                return false;
            }

            if (uiComponent.IsLoadingUIForm(mPokemonPartyUISerialId) == true)
            {
                return true;
            }

            if (uiComponent.HasUIForm(mPokemonPartyUISerialId) == true)
            {
                return true;
            }

            mPokemonPartyUISerialId = 0;

            return false;
        }

        private void ClosePokemonPartyUI()
        {
            if (mPokemonPartyUISerialId <= 0)
            {
                return;
            }

            UIComponent uiComponent = GameEntry.GetComponent<UIComponent>();

            if (uiComponent != null)
            {
                if (uiComponent.HasUIForm(mPokemonPartyUISerialId) == true || uiComponent.IsLoadingUIForm(mPokemonPartyUISerialId) == true)
                {
                    uiComponent.CloseUIForm(mPokemonPartyUISerialId);
                }
            }

            mPokemonPartyUISerialId = 0;
        }

        // 포켓몬 파티 UI 열기
        private void OpenPokemonPartyUI()
        {
            // 입력 이벤트 수신 확인
            Log.Info("[Party Debug] 1. 포켓몬 버튼 입력 감지)

            if (mBattleProcedure == null || mBattleProcedure.CanAcceptBattleInput != true || mIsIntroPlaying == true || mIsEscapePlaying == true || IsBattleMessagePlaying == true || mIsFightMenuOpen == true)
            {
                return;
            }

            // 하위 메뉴 중복 실행 및 취소 프레임 입력 방지
            if (Input.GetKeyDown(KeyCode.X) || IsBagUIOpen() == true || IsPokemonPartyUIOpen() == true)
            {
                return;
            }

            UIComponent uiComponent = GameEntry.GetComponent<UIComponent>();
            
            if (uiComponent == null)
            {
                return;
            }

            if (uiComponent.HasUIGroup(mPokemonPartyUIGroupName) != true)
            {
                Log.Error("Menu UI Group을 찾을 수 없습니다.");

                return;
            }

            SelectCommand(mPokemonPartyButtonIndex);

            // UGF를 통해 포켓몬 파티 UI 생성
            mPokemonPartyUISerialId = uiComponent.OpenUIForm(mPokemonPartyUIAssetName, mPokemonPartyUIGroupName, 0, false, null);

            // 포켓몬 파티 UI 생성 요청 확인
            Log.Info($"PokemonPartyUI Open : SerialId = {mPokemonPartyUISerialId}");
        }

        // 포켓몬 버튼 터치 입력 처리
        private bool TryOpenPokemonPartyByTouch()
        {
            if (Input.touchCount <= 0)
            {
                return false;
            }

            if (mButtonImages == null || mButtonImages.Length <= mPokemonPartyButtonIndex)
            {
                return false;
            }

            Image pokemonButton = mButtonImages[mPokemonPartyButtonIndex];

            if (pokemonButton == null)
            {
                return false;
            }

            UnityEngine.Touch touch = Input.GetTouch(0);
            
            if (touch.phase != UnityEngine.TouchPhase.Began)
            {
                return false;
            }

            // 터치 위치가 포켓몬 버튼 영역에 포함되는지 확인
            bool isTouched = RectTransformUtility.RectangleContainsScreenPoint(pokemonButton.rectTransform, touch.position, null);

            if (isTouched != true)
            {
                return false;
            }

            Log.Info("BattleUI : 포켓몬 버튼 터치 감지");

            SelectCommand(mPokemonPartyButtonIndex);

            OpenPokemonPartyUI();

            return true;
        }

        // 싸운다, 가방, 포켓몬, 도망 명령 입력 처리
        private void UpdateCommandMenu()
        {
            // 기본 메뉴에서 X키 입력 무시
            if (Input.GetKeyDown(KeyCode.X) == true)
            {
                return;
            }

            // 포켓몬 버튼 터치 입력 처리
            if (TryOpenPokemonPartyByTouch() == true)
            {
                return;
            }

            // C키 입력 시 현재 선택한 명령 실행
            if (Input.GetKeyDown(KeyCode.C) == true)
            {
                // 싸운다 버튼 선택 시 기술 메뉴 표시
                if (mSelectedIndex == 0)
                {
                    SetFightMenuVisible(true);
                }
                else if (mSelectedIndex == mBagButtonIndex)
                {
                    // 가방 UI 열기
                    OpenBagUI();
                }
                else if (mSelectedIndex == 2)
                {
                    // 포켓몬 파티 UI 열기
                    OpenPokemonPartyUI();
                }
                else if (mSelectedIndex == 3)
                {
                    // 도망 버튼 선택 시 전투 종료 전에 성공 메시지 표시
                    BeginBattleEscape();
                }

                return;
            }

            // 방향키 입력에 따라 다음 선택 인덱스 계산
            int nextIndex = mSelectedIndex;

            if (Input.GetKeyDown(KeyCode.LeftArrow) == true)
            {
                if (nextIndex % 2 == 1)
                {
                    nextIndex--;
                }
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) == true)
            {
                if (nextIndex % 2 == 0)
                {
                    nextIndex++;
                }
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) == true)
            {
                if (nextIndex >= 2)
                {
                    nextIndex -= 2;
                }
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) == true)
            {
                if (nextIndex < 2)
                {
                    nextIndex += 2;
                }
            }

            SelectCommand(nextIndex);
        }

        // 이전 명령 버튼에서 새 버튼으로 선택 표시 이동
        private void SelectCommand(int index)
        {
            if (index == mSelectedIndex)
            {
                return;
            }

            SetButtonSprite(mSelectedIndex, false);
            mSelectedIndex = index;
            SetButtonSprite(mSelectedIndex, true);

            Log.Info($"BattleUI : Selected Index = {mSelectedIndex}");
        }

        private void SetFightMenuVisible(bool isVisible)
        {
            // FightMenu를 열 때 해당 오브젝트가 없으면 처리 중단
            if (isVisible == true && mFightMenu == null)
            {
                Log.Warning("BattleUI : FightMenu를 찾을 수 없습니다.");

                return;
            }

            // 현재 FightMenu 활성화 상태 저장
            mIsFightMenuOpen = isVisible;

            if (isVisible)
            {
                ResetFightSelection();
            }

            // FightMenu 활성화 상태 변경
            SetUIVisible(mFightMenu, isVisible);

            // FightMenu 표시 시 기존 BottomUI 숨기기
            SetUIVisible(mBottomRoot, isVisible == false);
        }

        // BottomUI의 자식 4개를 버튼 순서대로 연결
        private void InitializeButtons()
        {
            mButtonImages = null;
            mNormalSprites = null;
            mSelectedSprites = null;

            // BottomUI가 연결되지 않았거나 자식 버튼이 4개 미만이면 초기화 중단
            if (mBottomRoot == null || mBottomRoot.childCount < 4)
            {
                Log.Error("BattleUI : BottomUI 또는 버튼 4개를 찾을 수 없습니다.");

                return;
            }

            float buttonWidth   = 340f;
            float buttonHeight  = 120f;

            Vector2[] positions =
            {
                new Vector2(170f, 65f),
                new Vector2(530f, 65f),
                new Vector2(170f, -65f),
                new Vector2(530f, -65f)
            };

            // 각 버튼의 Image 컴포넌트를 저장할 배열
            Image[] buttonImages = new Image[4];

            // Hierarchy에 등록된 버튼 GameObject 이름
            // 자식 인덱스 대신 이름으로 버튼 검색
            string[] buttonNames =
            {
                "FightButton",
                "BagButton",
                "PokemonButton",
                "RunButton"
            };

            // 선택되지 않은 버튼에 사용할 일반 Sprite
            // Inspector에 연결한 일반 Sprite를 배열에 저장
            Sprite[] normalSprites =
            {
                mFightNormalSprite,
                mBagNormalSprite,
                mPokemonNormalSprite,
                mRunNormalSprite
            };

            // 현재 선택된 버튼에 사용할 Sprite
            // Inspector에 연결한 선택 Sprite를 배열에 저장
            Sprite[] selectedSprites =
            {
                mFightSelectedSprite,
                mBagSelectedSprite,
                mPokemonSelectedSprite,
                mRunSelectedSprite
            };

            // 버튼 4개를 순서대로 검색하고 초기화
            for (int index = 0; index < positions.Length; index++)
            {
                // BottomUI의 자식 중 이름이 일치하는 버튼 검색
                Transform buttonTransform = mBottomRoot.Find(buttonNames[index]);

                // 버튼의 위치와 크기를 조정하기 위해 RectTransform으로 변환
                RectTransform buttonRect = buttonTransform as RectTransform;

                // 버튼이나 RectTransform이 없으면 초기화 중단
                if (buttonRect == null)
                {
                    Log.Error($"BattleUI : {buttonNames[index]}을 찾을 수 없습니다.");

                    return;
                }

                // 버튼의 Anchor를 부모 BottomUI 중앙에 고정
                buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
                buttonRect.anchorMax = new Vector2(0.5f, 0.5f);

                // 버튼 자체의 기준점을 중앙으로 설정
                buttonRect.pivot = new Vector2(0.5f, 0.5f);

                buttonRect.anchoredPosition = positions[index];
                buttonRect.sizeDelta        = new Vector2(buttonWidth, buttonHeight);

                buttonRect.localScale       = Vector3.one;

                Image buttonImage           = buttonRect.GetComponent<Image>();

                if (buttonImage == null)
                {
                    Log.Error($"BattleUI : {buttonNames[index]}에 Image가 없습니다.");

                    return;
                }

                // 버튼의 Unity UI Button 컴포넌트 유무 확인
                Button button = buttonRect.GetComponent<Button>();

                if (index == mBagButtonIndex)
                {
                    // 가방 이미지 클릭을 기본 명령 메뉴와 같은 함수에 연결
                    if (button == null)
                    {
                        button = buttonRect.gameObject.AddComponent<Button>();
                    }

                    button.navigation = new Navigation { mode = Navigation.Mode.None };
                    // 전투 UI를 다시 열 때 클릭 중복 처리 방지
                    button.onClick.RemoveListener(OpenBagUI);
                    button.onClick.AddListener(OpenBagUI);
                }

                // 포켓몬 버튼 클릭 이벤트 연결
                else if (index == mPokemonPartyButtonIndex)
                {
                    if (button == null)
                    {
                        button = buttonRect.gameObject.AddComponent<Button>();
                    }

                    // Unity 기본 방향키 Navigation 비활성화
                    button.navigation = new Navigation
                    {
                        mode = Navigation.Mode.None
                    };

                    // 포켓몬 버튼 클릭 감지 활성화
                    buttonImage.raycastTarget = true;

                    // 포켓몬 파티 UI 중복 이벤트 등록 방지
                    button.onClick.RemoveListener(OpenPokemonPartyUI);
                    button.onClick.AddListener(OpenPokemonPartyUI);

                    Log.Info("BattleUI : 포켓몬 버튼 이벤트 연결 완료");
                }

                if (button != null)
                {
                    // Unity Button의 기본 색상 및 Sprite 전환 비활성화
                    // BattleUI의 SetButtonSprite()에서 Sprite 변경 직접 처리
                    button.transition = Selectable.Transition.None;
                }

                // Image 색상을 흰색으로 설정해 Sprite 원본 색상 유지
                buttonImage.color = Color.white;

                // 현재 버튼의 Image 컴포넌트를 배열에 저장
                buttonImages[index] = buttonImage;

                // Inspector에 일반 Sprite가 연결되지 않은 경우
                if (normalSprites[index] == null)
                {
                    // 현재 Image 컴포넌트의 Source Image를 일반 Sprite로 사용
                    normalSprites[index] = buttonImage.sprite;

                    // 일반 Sprite 미연결 경고
                    Log.Warning($"BattleUI:{buttonNames[index]} 일반 Sprite 미연결." +
                        $"현재 Source Image를 사용합니다.");
                }

                // 일반 Sprite로 사용할 기본 이미지 유무 확인
                if (normalSprites[index] == null)
                {
                    // 복원할 기본 이미지도 없으면 오류 출력
                    Log.Error($"BattleUI : {buttonNames[index]}에 Sprite가 없습니다.");
                }

                // 선택 Sprite가 없으면 일반 Sprite로 대체할 수 있으므로 경고만 출력
                if (selectedSprites[index] == null)
                {
                    Log.Warning($"BattleUI : {buttonNames[index]} 선택 Sprite 미연결.");
                }
            }

            // 초기화한 Image와 Sprite 배열을 멤버 변수에 저장
            // 이후 OnUpdate()와 SetButtonSprite()에서 사용
            mButtonImages       = buttonImages;
            mNormalSprites      = normalSprites;
            mSelectedSprites    = selectedSprites;
            mSelectedIndex      = 0;

            // 모든 버튼에 현재 선택 상태에 맞는 Sprite 적용
            for (int index = 0; index < mButtonImages.Length; index++)
            {
                // 선택된 버튼에 선택 Sprite 적용
                // 선택되지 않은 버튼에 일반 Sprite 적용
                SetButtonSprite(index, index == mSelectedIndex);
            }

            // 버튼 4개 초기화 완료 로그 출력
            Log.Info("BattleUI : 버튼 초기화 완료");
        }

        // 지정한 버튼 하나의 Sprite만 변경
        private void SetButtonSprite(int index, bool isSelected)
        {
            if (mButtonImages == null || mNormalSprites == null || mSelectedSprites == null)
            {
                return;
            }

            if (index < 0 || index >= mButtonImages.Length)
            {
                return;
            }

            Image buttonImage = mButtonImages[index];

            if (buttonImage == null)
            {
                return;
            }

            Sprite targetSprite = mNormalSprites[index];

            if (isSelected == true && mSelectedSprites[index] != null)
            {
                targetSprite = mSelectedSprites[index];
            }

            // 현재 Sprite와 대상 Sprite가 다를 때만 교체
            if (buttonImage.sprite != targetSprite)
            {
                buttonImage.sprite = targetSprite;
            }

            // Sprite 교체 시 항상 원래 색상 유지
            buttonImage.color = Color.white;
        }

        private void SetUIRect(Transform target, Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition, Vector2 size, Vector2 localPosition)
        {
            if (target == null)
            {
                return;
            }

            RectTransform rect          = target as RectTransform;
            RectTransform parentRect    = target.parent as RectTransform;

            if (rect != null)
            {
                rect.pivot      = pivot;
                rect.sizeDelta  = size;

                if (parentRect != null)
                {
                    rect.anchorMin          = anchor;
                    rect.anchorMax          = anchor;
                    rect.anchoredPosition   = anchoredPosition;
                }
                else
                {
                    rect.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
                }
            }
            else
            {
                // 일반 Transform에도 위치 적용
                target.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            }

            // RectTransform과 Transform 모두 Scale 초기화
            target.localScale = Vector3.one;
        }

        // UI 활성화 및 비활성화
        private void SetUIVisible(Transform status, bool isVisible)
        {
            if (status == null)
            {
                return;
            }

            if (status.gameObject.activeSelf != isVisible)
            {
                status.gameObject.SetActive(isVisible);
            }
        }

        protected internal override void OnClose(bool isShutdown, object userData)
        {
            // 전투 종료 시 가방 UI 종료
            if (isShutdown != true)
            {
                CloseBagUI();

                // 포켓몬 파티 UI 종료
                ClosePokemonPartyUI();
            }

            // 가방 UI SerialId 초기화
            mBagUISerialId = 0;

            // 포켓몬 파티 UI SerialId 초기화
            mPokemonPartyUISerialId = 0;

            mBattleMessages.Clear();

            // [추가] 전투 메시지 상태 초기화
            IsBattleMessagePlaying          = false;
            mBattleMessageElapsedSeconds    = 0f;
            mBattleMessageFrame             = -1;

            // 메시지 상태 초기화
            mIsIntroPlaying         = false;
            mIntroMessageIndex      = 0;
            mIntroElapsedSeconds    = 0f;
            mIntroPlayerName        = null;
            mIsEscapePlaying        = false;
            mEscapeElapsedSeconds   = 0f;

            SetUIVisible(mMessagePanel, false);

            // 다음 전투에 남지 않도록 이전 포켓몬의 이름과 능력치 표시 초기화
            SetPokemonStatus(null, null);

            // 다음 배틀에서 기본 메뉴가 먼저 열리도록 상태 초기화
            SetFightMenuVisible(false);

            // BattleUI 종료 시 버튼 Sprite를 기본 상태로 복원
            if (mButtonImages != null && mNormalSprites != null)
            {
                for (int index = 0; index < mButtonImages.Length; index++)
                {
                    Image buttonImages = mButtonImages[index];

                    if (mButtonImages[index] != null)
                    {
                        buttonImages.sprite = mNormalSprites[index];
                        buttonImages.color = Color.white;
                    }
                }
            }

            mButtonImages       = null;
            mNormalSprites      = null;
            mSelectedSprites    = null;

            mSelectedIndex      = 0;

            Log.Info("BattleUI : Close");

            base.OnClose(isShutdown, userData);
        }

        // <summary>
        // 전투에 참가한 포켓몬의 실제 데이터를 각 상태창에 표시
        // </summary>
        internal void SetPokemonStatus(PokemonData enemyPokemon, PokemonData playerPokemon)
        {
            mEnemyStatusView?.SetPokemon(enemyPokemon);
            mPlayerStatusView?.SetPokemon(playerPokemon);

            IReadOnlyList<PokemonSkillInfo> skills = playerPokemon?.Skills;

            if (mFightSkills != skills)
            {
                mFightSkills = skills;

                if (mIsFightMenuOpen)
                {
                    ResetFightSelection();
                }
            }
        }

        // 대기열의 다음 메시지 출력
        private void ShowNextBattleMessage()
        {
            if (mBattleMessages.Count == 0)
            {
                IsBattleMessagePlaying = false;

                SetUIVisible(mMessagePanel, false);

                return;
            }

            IsBattleMessagePlaying          = true;
            mBattleMessageElapsedSeconds    = 0f;
            mBattleMessageFrame             = Time.frameCount;

            string message = mBattleMessages.Dequeue();

            ShowBattleMessage(message);
        }

        // 전투 메시지 출력 시간 관리
        private void UpdateBattleMessage(float realElapsedSeconds)
        {
            if (IsBattleMessagePlaying != true)
            {
                return;
            }

            // 기술 선택에 사용한 C키 입력으로 인한 메시지 건너뛰기 방지
            if (mBattleMessageFrame == Time.frameCount)
            {
                return;
            }

            mBattleMessageElapsedSeconds += realElapsedSeconds;

            if (Input.GetKeyDown(KeyCode.C) != true && mBattleMessageElapsedSeconds < mMessageDuration)
            {
                return;
            }

            ShowNextBattleMessage();
        }


        // 전투 메시지를 대기열에 추가
        public void AddBattleMessage(string message)
        {
            if (string.IsNullOrEmpty(message) == true)
            {
                return;
            }

            if (mMessagePanel == null || mMessageLabel == null)
            {
                return;
            }

            mBattleMessages.Enqueue(message);

            if (IsBattleMessagePlaying != true)
            {
                ShowNextBattleMessage();
            }
        }

        [System.Serializable]
        private class PokemonStatusView
        {
            [SerializeField] private TMP_Text mNameLabel;
            [SerializeField] private TMP_Text mHPLabel;
            [SerializeField] private TMP_Text mLevelLabel;
            [SerializeField] private TMP_Text mActionLabel;
            [SerializeField] private RectTransform mHPFill;

            private PokemonData mDisplayedPokemon;
            private int mDisplayedHP;
            private int mDisplayedMaxHP;
            private int mDisplayedLevel;
            private int mDisplayedAction;

            public void SetPokemon(PokemonData pokemon)
            {
                if (pokemon == null)
                {
                    if (mDisplayedPokemon != null)
                    {
                        mDisplayedPokemon = null;

                        SetLabel(mNameLabel,    string.Empty);
                        SetLabel(mHPLabel,      string.Empty);
                        SetLabel(mLevelLabel,   string.Empty);
                        SetHPFill(0);
                    }

                    return;
                }

                // 값이 같으면 텍스트와 게이지 갱신 생략
                if (mDisplayedPokemon == pokemon && mDisplayedHP == pokemon.CurrentHP && mDisplayedMaxHP == pokemon.MaxHP && mDisplayedLevel == pokemon.Level)
                {
                    return;
                }

                mDisplayedPokemon   = pokemon;
                mDisplayedHP        = pokemon.CurrentHP;
                mDisplayedMaxHP     = pokemon.MaxHP;
                mDisplayedLevel     = pokemon.Level;

                SetLabel(mNameLabel,    pokemon.Name);
                SetLabel(mHPLabel,      $"{pokemon.CurrentHP}/{pokemon.MaxHP}");
                SetLabel(mLevelLabel,   $"Lv. {pokemon.Level}");

                // 최대 체력이 0이면 빈 게이지 표시
                float hpRatio = 0f;

                if (pokemon.MaxHP > 0)
                {
                    hpRatio = (float)pokemon.CurrentHP / pokemon.MaxHP;
                }

                SetHPFill(hpRatio);
            }

            private static void SetLabel(TMP_Text label, string text)
            {
                if (label != null)
                {
                    label.text = text;
                }
            }

            // 게이지 왼쪽을 고정하고 남은 체력 비율에 맞춰 너비 조절
            private void SetHPFill(float ratio)
            {
                if (mHPFill != null)
                {
                    mHPFill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
                }
            }
        }
    }
}
