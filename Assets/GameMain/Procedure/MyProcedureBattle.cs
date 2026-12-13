using GameFramework.Event;
using UnityEngine;
using UnityGameFramework.Runtime;

using ProcedureOwner = GameFramework.Fsm.IFsm<GameFramework.Procedure.IProcedureManager>;

namespace Monster
{
    public enum EBattleStateType
    {
        WaitingForCommand,
        SkillSelected,
        WaitingForEnemyMessage,
        BattleEndPending,
        EnemyAttackPending
    }

    public class MyProcedureBattle : MyProcedureBase
    {
        private const string mBattleSceneAssetName = "Assets/Scenes/Battle.unity";

        // UI Component에 등록한 Battle UI Group 이름
        private const string mBattleUIGroupName = "Battle";
        private const string mBattleUIAssetName = "BattleUI";

        private const string mBattleBackgroundUIGroupName = "BattleBackground";

        // Battle에서 항상 사용하는 하단 공통 UI Form
        private EventComponent mEventComponent;
        private SceneComponent mSceneComponent;

        // UGF UI를 열고 닫는 데 사용
        private UIComponent mUIComponent;
        private BattlePokemonSpawner mPokemonSpawner;

        // 플레이어가 선택한 기술
        private PokemonSkillInfo mSelectedPlayerSkill;

        // 현재 테스트용 상대 포켓몬의 도감 번호
        private int mEnemyPokemonId = 133;

        // 현재 열려 있는 배틀 배경 UI의 SerialId
        private int mBattleBackgroundSerialId = 0;

        // 현재 열려 있는 공통 Battle UI의 SerialId
        private int mBattleUISerialId = 0;

        // 현재 전투 상태
        private EBattleStateType mBattleState = EBattleStateType.WaitingForCommand;

        // 전투 행동 사이의 대기 시간
        private const float mBattleActionInterval   = 5f;

        // 다음 전투 행동이 가능한 시간
        private float mNextBattleActionTime         = 0f;

        private bool mSceneLoaded       = false;
        private bool mBattleFinished    = false;
        private bool mPokemonSpawnRequested = false;

        public override bool UseNativeDialog => false;

        // 전투 명령 입력 가능 여부
        internal bool CanAcceptBattleInput
        {
            get
            {
                return mBattleFinished != true && mBattleState == EBattleStateType.WaitingForCommand;
            }
        }

        protected override void OnEnter(ProcedureOwner procedureOwner)
        {
            base.OnEnter(procedureOwner);

            Log.Info("MyProcedureBattle : Enter");

            // Battle Procedure 상태 초기화
            mSceneLoaded            = false;
            mBattleFinished         = false;
            mPokemonSpawnRequested  = false;

            mSelectedPlayerSkill    = null;

            // 현재 열려 있는 Battle Background UI의 SerialId 초기화
            mBattleBackgroundSerialId   = 0;

            // BattleUI SerialiId 초기화
            mBattleUISerialId           = 0;

            // GameFramework의 EventComponent 조회
            mEventComponent     = GameEntry.GetComponent<EventComponent>();

            // GameFramework의 SceneComponent 조회
            mSceneComponent     = GameEntry.GetComponent<SceneComponent>();

            // GameFramework의 UIComponent 조회
            mUIComponent        = GameEntry.GetComponent<UIComponent>();

            // 전투 상태 초기화
            mBattleState        = EBattleStateType.WaitingForCommand;

            // 전투 행동 대기 시간 초기화
            mNextBattleActionTime = 0f;

            // EventComponent가 없으면 이벤트를 처리할 수 없으므로 종료
            if (mEventComponent == null)
            {
                Log.Error("EventComponent를 찾을 수 없습니다.");

                return;
            }

            // SceneComponent가 없으면 Battle Scene을 로드할 수 없으므로 종료
            if (mSceneComponent == null)
            {
                Log.Error("SceneComponent를 찾을 수 없습니다.");

                return;
            }

            // UIComponent가 없으면 Battle UI Group을 생성할 수 없으므로 종료
            if (mUIComponent == null)
            {
                Log.Error("UIComponent를 찾을 수 없습니다.");

                return;
            }

            // Runtime UIManager에 Battle UI Group이 있는지 확인
            if (mUIComponent.HasUIGroup(mBattleUIGroupName) != true)
            {
                Log.Info("Battle UI Group이 존재하지 않습니다. 생성합니다.");

                // Battle UI Group을 Depth 0으로 생성
                bool addResult = mUIComponent.AddUIGroup(mBattleUIGroupName, 0);

                // UI Group 생성 실패 시 OpenUIForm을 사용할 수 없으므로 종료
                if (addResult != true)
                {
                    Log.Error("Battle UI Group 생성에 실패했습니다.");

                    return;
                }
            }

            if (mUIComponent.HasUIGroup(mBattleBackgroundUIGroupName) != true)
            {
                bool addResult = mUIComponent.AddUIGroup(mBattleBackgroundUIGroupName, -1);

                if (addResult != true)
                {
                    Log.Error("BattleBackground UI Group 생성에 실패했습니다.");

                    return;
                }
            }

            // Battle Scene Load 성공 이벤트 등록
            mEventComponent.Subscribe(LoadSceneSuccessEventArgs.EventId,    OnLoadSceneSuccess);

            // Battle Scene Load 실패 이벤트 등록
            mEventComponent.Subscribe(LoadSceneFailureEventArgs.EventId,    OnLoadSceneFailure);

            // UI Form 실행 성공 이벤트 등록
            mEventComponent.Subscribe(OpenUIFormSuccessEventArgs.EventId,   OnOpenUIFormSuccess);

            // UI Form 실행 실패 이벤트 등록
            mEventComponent.Subscribe(OpenUIFormFailureEventArgs.EventId,   OnOpenUIFormFailure);

            // 전투 포켓몬 생성 성공 이벤트 등록
            mEventComponent.Subscribe(ShowEntitySuccessEventArgs.EventId, OnShowBattleEntitySuccess);

            // 전투 포켓몬 생성 실패 이벤트 등록
            mEventComponent.Subscribe(ShowEntityFailureEventArgs.EventId, OnShowBattleEntityFailure);

            // Battle Scene 로드
            mSceneComponent.LoadScene(mBattleSceneAssetName);
        }

        /// <summary>
        /// 배틀 중 포켓몬을 소환하고 적 체력을 갱신하며, 종료 요청 시 필드로 복귀
        /// </summary>
        protected override void OnUpdate(ProcedureOwner procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            // Battle Scene이 준비될 때까지 입력 처리와 배틀 진행 보류
            if (mSceneLoaded != true)
            {
                return;
            }

            if (mBattleFinished != true)
            {
                // JSON 로딩과 초기 파티 생성이 늦어져도 준비가 끝난 프레임에 소환
                TrySpawnBattlePokemon();

                UpdateBattlePokemon();
            }

            // 적 처치나 도망 등으로 종료 요청이 들어올 때까지 현재 배틀 유지
            if (mBattleFinished != true)
            {
                return;
            }

            Log.Info("MyProcedureBattle -> MyProcedureMain");

            // Main 초기화 시 저장한 필드 위치와 방향 복원
            ChangeState<MyProcedureMain>(procedureOwner);
        }

        // <summary>
        // 소환된 엔티티에서 전투 데이터를 가져오고 피해 처리 후 상태창 갱신
        // </summary>
        private void UpdateBattlePokemon()
        {
            if (mPokemonSpawner == null || mUIComponent == null)
            {
                return;
            }

            EntityComponent entityComponent = GameEntry.GetComponent<EntityComponent>();

            if (entityComponent == null)
            {
                return;
            }

            int enemyEntityId   = mPokemonSpawner.EnemyEntityId;
            int playerEntityId  = mPokemonSpawner.PlayerEntityId;

            // 적 엔티티 ID로 조회한 엔티티가 있으면 Logic을 BattlePokemon 타입으로 변환
            BattlePokemon enemyPokemon  = entityComponent.GetEntity(enemyEntityId)?.Logic as BattlePokemon;

            // 플레이어 엔티티  ID로 조회한 엔티티가 있으면 Logic을 BattlePokemon 타입으로 변환
            BattlePokemon playerPokemon = entityComponent.GetEntity(playerEntityId)?.Logic as BattlePokemon;

            // 적 포켓몬과 PokemonData가 모두 있으면 능력치 조회
            PokemonData enemyStats       = enemyPokemon?.PokemonData?.Stats;

            // 플레이어 포켓몬과 PokemonData가 모두 있으면 능력치 조회
            PokemonData playerStats      = playerPokemon?.PokemonData?.Stats;

            BattleUI battleUI       = mUIComponent.GetUIForm(mBattleUISerialId)?.Logic as BattleUI;

            // BattleUI가 열릴 때까지 상태창 갱신 보류
            if (battleUI == null)
            {
                return;
            }

            // 준비된 포켓몬의 이름, 체력, 기술을 UI에 전달
            battleUI.SetPokemonStatus(enemyStats, playerStats);

            // 공격 동작과 메시지가 모두 끝날 때까지 다음 차례 대기
            if (enemyPokemon?.IsAttackPlaying == true || playerPokemon?.IsAttackPlaying == true)
            {
                return;
            }

            if (battleUI.IsIntroPlaying == true || battleUI.IsEscapePlaying == true || battleUI.IsBattleMessagePlaying == true)
            {
                return;
            }

            // 기절 메시지가 끝나면 필드로 복귀
            if (mBattleState == EBattleStateType.BattleEndPending)
            {
                FinishBattle();

                return;
            }

            // 기절한 포켓몬이 있으면 다음 공격 생략
            if (playerStats == null || enemyStats == null || CheckFaintedPokemon(playerStats, enemyStats))
            {
                return;
            }

            // 플레이어가 먼저 행동하고 각 공격의 메시지가 끝날 때까지 대기
            switch (mBattleState)
            {
                // 플레이어가 사용할 기술을 선택하는 상태
                case EBattleStateType.SkillSelected:
                    
                    // 플레이어 공격 후 상대가 공격할 수 있도록 상태 전환
                    mBattleState = EBattleStateType.EnemyAttackPending;

                    // 상대의 공격 시점을 플레이어 공격 5초 후로 설정
                    mNextBattleActionTime = Time.unscaledTime + mBattleActionInterval;

                    // 플레이어가 선택한 기술로 상대 포켓몬 공격
                    ExecuteAttack(playerPokemon, enemyPokemon, mSelectedPlayerSkill);
                    
                    break;

                // 플레이어 공격 후 상대 공격을 기다리는 상태
                case EBattleStateType.EnemyAttackPending:

                    // 상대의 공격 메시지가 끝날 때까지 기다리는 상태로 전환
                    mBattleState = EBattleStateType.WaitingForEnemyMessage;

                    // 전투 턴 종료 시점을 상대 공격 5초 후로 설정
                    mNextBattleActionTime = Time.unscaledTime + mBattleActionInterval;

                    // 상대 포켓몬이 기술을 선택해 플레이어의 포켓몬 공격
                    ExecuteEnemyAttack(enemyPokemon, playerPokemon);
                    
                    break;

                // 상대의 공격 메시지 출력이 끝나기를 기다리는 상태
                case EBattleStateType.WaitingForEnemyMessage:
                    
                    // 상대의 마지막 메시지가 끝나면 다음 명령 접수
                    CompleteBattleTurn();
                    
                    break;
            }
        }

        protected override void OnLeave(ProcedureOwner procedureOwner, bool isShutdown)
        {
            Log.Info("MyProcedureBattle : Leave");

            // UI 상태와 관계없이 생성되었거나 로딩 중인 배틀 Entity 회수
            if (mPokemonSpawner != null)
            {
                mPokemonSpawner.DespawnBattlePokemon();

                mPokemonSpawner = null;
            }

            if (isShutdown != true && mEventComponent != null)
            {
                if (mEventComponent.Check(LoadSceneSuccessEventArgs.EventId, OnLoadSceneSuccess) == true)
                {
                    mEventComponent.Unsubscribe(LoadSceneSuccessEventArgs.EventId, OnLoadSceneSuccess);
                }

                if (mEventComponent.Check(LoadSceneFailureEventArgs.EventId, OnLoadSceneFailure) == true)
                {
                    mEventComponent.Unsubscribe(LoadSceneFailureEventArgs.EventId, OnLoadSceneFailure);
                }

                if (mEventComponent.Check(OpenUIFormSuccessEventArgs.EventId, OnOpenUIFormSuccess) == true)
                {
                    mEventComponent.Unsubscribe(OpenUIFormSuccessEventArgs.EventId, OnOpenUIFormSuccess);
                }

                if (mEventComponent.Check(OpenUIFormFailureEventArgs.EventId, OnOpenUIFormFailure) == true)
                {
                    mEventComponent.Unsubscribe(OpenUIFormFailureEventArgs.EventId, OnOpenUIFormFailure);
                }

                if (mEventComponent.Check(ShowEntitySuccessEventArgs.EventId, OnShowBattleEntitySuccess) == true)
                {
                    mEventComponent.Unsubscribe(ShowEntitySuccessEventArgs.EventId, OnShowBattleEntitySuccess);
                }

                if (mEventComponent.Check(ShowEntityFailureEventArgs.EventId, OnShowBattleEntityFailure) == true)
                {
                    mEventComponent.Unsubscribe(ShowEntityFailureEventArgs.EventId, OnShowBattleEntityFailure);
                }
            }

            // 게임 종료 중에는 UI Form을 직접 닫지 않음
            // 이미 열렸거나 로딩 중인 UI Form만 닫기
            if (isShutdown != true && mUIComponent != null)
            {
                // 로딩 중인 UI도 취소해 필드 복귀 후 배틀 UI 표시 방지
                if (mBattleUISerialId > 0 && (mUIComponent.HasUIForm(mBattleUISerialId) || mUIComponent.IsLoadingUIForm(mBattleUISerialId)))
                {
                    // 배경 SerialId 대신 BattleUI SerialId 사용
                    mUIComponent.CloseUIForm(mBattleUISerialId);
                }

                if (mBattleBackgroundSerialId > 0 && (mUIComponent.HasUIForm(mBattleBackgroundSerialId) || mUIComponent.IsLoadingUIForm(mBattleBackgroundSerialId)))
                {
                    mUIComponent.CloseUIForm(mBattleBackgroundSerialId);
                }
            }

            if (isShutdown != true && mSceneComponent != null && mSceneComponent.SceneIsLoaded(mBattleSceneAssetName) == true)
            {
                Log.Info("Battle Scene Unload");

                mSceneComponent.UnloadScene(mBattleSceneAssetName);
            }

            mSceneLoaded    = false;
            mBattleFinished = false;

            mBattleBackgroundSerialId   = 0;
            mBattleUISerialId           = 0;

            mEventComponent = null;
            mSceneComponent = null;
            mUIComponent    = null;

            base.OnLeave(procedureOwner, isShutdown);
        }

        private void OnLoadSceneSuccess(object sender, GameEventArgs eventArgs)
        {
            // 전달받은 이벤트를 Scene Load 성공 이벤트로 변환
            LoadSceneSuccessEventArgs ne = eventArgs as LoadSceneSuccessEventArgs;

            // 정상적인 Scene Load Success 이벤트가 아니면 처리 없이 종료
            if (ne == null)
            {
                return;
            }

            // 현재 로드된 Scene이 Battle Scene인지 확인
            if (ne.SceneAssetName != mBattleSceneAssetName)
            {
                return;
            }

            Log.Info("Battle Scene Load Success");

            // Battle Scene 로드 완료 상태 저장
            mSceneLoaded = true;

            // 배경 UI 로딩 전에 몬스터 소환 요청
            EntityComponent entityComponent = GameEntry.GetComponent<EntityComponent>();

            if (entityComponent == null)
            {
                Log.Error("EntityComponent를 찾을 수 없습니다.");

                return;
            }

            // 기존 Spawner가 있으면 재사용
            mPokemonSpawner = GameEntry.GetComponent<BattlePokemonSpawner>();

            if (mPokemonSpawner == null)
            {
                // Spawnwer가 없으면 EntityComponent와 같은 오브젝트에 생성
                mPokemonSpawner = entityComponent.gameObject.AddComponent<BattlePokemonSpawner>();

                Log.Info("MyProcedureBattle : BattlePokemonSpawner 생성 완료");
            }

            TrySpawnBattlePokemon();

            // mBattle UI Group 확인
            if (mUIComponent == null)
            {
                Log.Error("UIComponent를 찾을 수 없습니다.");

                return;
            }

            // Runtime에 Battle UI Group이 있는지 확인
            if (mUIComponent.HasUIGroup(mBattleUIGroupName) != true)
            {
                Log.Error(
                    $"Battle UI Group을 찾을 수 없습니다. " +
                    $"Group = {mBattleUIGroupName}");

                return;
            }

            if (mUIComponent.HasUIGroup(mBattleBackgroundUIGroupName) != true)
            {
                Log.Error("BattleBackground UI Group을 찾을 수 없습니다.");

                return;
            }

            // RPGGame 유지 여부 확인
            if (RPGGame.Instance == null)
            {
                Log.Error(
                    "RPGGame.Instance를 찾을 수 없습니다.");

                return;
            }

            // 맵에 맞는 Battle Background를 가져올 수 있도록 BattleBackgroundManager 존재 여부 확인
            if (RPGGame.Instance.BattleBackgroundManager == null)
            {
                Log.Error("BattleBackgroundManager를 찾을 수 없습니다.");

                return;
            }

            // 현재 Battle이 발생한 Map 이름 조회
            string battleMapName = RPGGame.Instance.BattleMapName;

            // Battle Background Addressable 이름 조회
            string backgroundAssetName = RPGGame.Instance.BattleBackgroundManager.GetBackgroundAssetName(battleMapName);

            // 배경 Addressable 이름이 없으면 Background UI를 열 수 없으므로 종료
            if (string.IsNullOrEmpty(backgroundAssetName) == true)
            {
                Log.Error($"Battle Background를 찾을 수 없습니다. " + $"Map = {battleMapName}");

                return;
            }

            // 배경 전용 그룹에서 Route_bg 열기
            mBattleBackgroundSerialId = mUIComponent.OpenUIForm(backgroundAssetName, mBattleBackgroundUIGroupName, 0, false, battleMapName);

            Log.Info(
                $"Battle Background Open : {backgroundAssetName}," +
                $"SerialId = {mBattleBackgroundSerialId}");

            // background보다 위에 표시되도록 Priority를 1로 설정
            mBattleUISerialId = mUIComponent.OpenUIForm(mBattleUIAssetName, mBattleUIGroupName, 0, false, mEnemyPokemonId);

            Log.Info($"Battle UI Open : {mBattleUIAssetName}," +
                $"SerialId = {mBattleUISerialId}");
        }

        /// <summary>
        /// JSON 로딩과 파티 구성이 완료되면 전투 포켓몬 생성을 한 번만 요청
        /// </summary>
        private void TrySpawnBattlePokemon()
        {
            // 필요한 객체를 확인하고 배틀이 끝났거나 이미 요청했다면 소환 생략
            if (mBattleFinished || mPokemonSpawnRequested || mPokemonSpawner == null || RPGGame.Instance == null)
            {
                return;
            }

            PokemonDatabase database = RPGGame.Instance.PokemonDatabase;
            PokemonPartyManager party = RPGGame.Instance.PokemonPartyManager;
            if (database == null || !database.mIsLoaded || party == null || party.Count == 0)
            {
                // 아직 준비 중이면 반환한 뒤 다음 프레임의 OnUpdate에서 재확인
                return;
            }

            // 반복 갱신 시 중복 요청을 막기 위해 소환 호출 전에 요청 여부 표시
            mPokemonSpawnRequested = true;
            mPokemonSpawner.SpawnBattlePokemon(mEnemyPokemonId);
            Log.Info($"MyProcedureBattle : 전투 포켓몬 생성 요청 완료, EnemyPokemonId = {mEnemyPokemonId}");
        }

        // UGF에서 전투 포켓몬 생성 성공 여부 확인
        private void OnShowBattleEntitySuccess(object sender, GameEventArgs eventArgs)
        {
            ShowEntitySuccessEventArgs args = eventArgs as ShowEntitySuccessEventArgs;

            if (args == null || args.Entity == null || args.Entity.EntityGroup == null)
            {
                return;
            }

            // BattlePokemon 그룹에 속한 엔티티만 처리
            if (args.Entity.EntityGroup.Name != "BattlePokemon")
            {
                return;
            }

            Log.Info($"[Battle Debug] ShowEntity 성공 :" +
                $"EntityId = {args.Entity.Id}," +
                $"Asset = {args.Entity.EntityAssetName}");
        }

        // UGF에서 전투 포켓몬 생성 실패 시 로그 출력
        private void OnShowBattleEntityFailure(object sender, GameEventArgs eventArgs)
        {
            ShowEntityFailureEventArgs ne = eventArgs as ShowEntityFailureEventArgs;

            if (ne == null)
            {
                return;
            }

            if (ne.EntityGroupName != "BattlePokemon")
            {
                return;
            }

            Log.Error($"Battle Pokemon 생성 실패 : EntityId = {ne.EntityId}, Asset = {ne.EntityAssetName}, Error = {ne.ErrorMessage}");
        }

        private void OnLoadSceneFailure(object sender, GameEventArgs eventArgs)
        {
            LoadSceneFailureEventArgs ne = eventArgs as LoadSceneFailureEventArgs;

            if (ne == null)
            {
                return;
            }

            if (ne.SceneAssetName != mBattleSceneAssetName)
            {
                return;
            }

            Log.Error("Battle Scene Load Failure : {0}", ne.ErrorMessage);
        }

        private void OnOpenUIFormSuccess(object sender, GameEventArgs eventArgs)
        {
            // 전달받은 이벤트를 UI Form Open Success 이벤트로 변환
            OpenUIFormSuccessEventArgs ne = eventArgs as OpenUIFormSuccessEventArgs;

            // OpenUISuccessEventArgs가 아니면 처리 없이 종료
            if (ne == null)
            {
                return;
            }

            // 실제로 열린 UI Form 이름 출력
            Log.Info($"Battle UI Open Success : " + $"{ne.UIForm.UIFormAssetName}");
        }

        private void OnOpenUIFormFailure(object sender, GameEventArgs eventArgs)
        {
            // 전달받은 GameEventArgs를 UI Form 열기 실패 이벤트로 변환
            OpenUIFormFailureEventArgs ne = eventArgs as OpenUIFormFailureEventArgs;

            // OpenUIFormFialureEventArgs가 아니면 처리 없이 종료
            if (ne == null)
            {
                return;
            }

            // 열기에 실패한 UI Form과 실패 원인을 Console에 출력
            Log.Error($"Battle UI Open Failure : " +
                $"{ne.UIFormAssetName}, " +
                $"Error = {ne.ErrorMessage}");
        }

        /// <summary>
        /// 배틀 종료 플래그를 설정하고 OnUpdate에서 Main 전환 처리
        /// 여러 곳에서 종료를 요청해도 최초 요청만 처리
        /// </summary>
        public void FinishBattle()
        {
            if (mBattleFinished)
            {
                return;
            }

            Log.Info("Battle Finish");

            mBattleFinished = true;
        }

        // 플레이어가 선택한 기술 저장
        public void SelectPlayerSkill(PokemonSkillInfo skill)
        {
            if (skill == null || skill.CurrentPP <= 0)
            {
                return;
            }

            if (mBattleFinished == true)
            {
                return;
            }

            // 명령 대기 상태에서만 기술 선택 가능
            if (mBattleState != EBattleStateType.WaitingForCommand)
            {
                return;
            }

            mSelectedPlayerSkill = skill;

            // 기술 선택 완료 상태로 변경
            mBattleState = EBattleStateType.SkillSelected;

            Log.Info($"플레이어 선택 기술 : {mSelectedPlayerSkill.Name}");
        }

        // 상대 차례에 사용할 기술을 선택해 플레이어에게 적용
        private void ExecuteEnemyAttack(BattlePokemon enemyPokemon, BattlePokemon playerPokemon)
        {
            BattleEnemyAI enemyAI = GameEntry.GetComponent<BattleEnemyAI>();

            if (enemyAI == null)
            {
                Log.Error("BattleEnemyAI를 찾을 수 없습니다.");

                return;
            }

            PokemonData enemyStats = enemyPokemon.PokemonData.Stats;
            PokemonSkillInfo enemySkill = enemyAI.SelectSkill(enemyStats);
            if (enemySkill == null)
            {
                AddBattleMessage($"{enemyStats.Name}은(는) 사용할 수 있는 기술이 없다!");
                return;
            }

            ExecuteAttack(enemyPokemon, playerPokemon, enemySkill);
        }

        // 선택한 기술로 상대 포켓몬 공격
        private void ExecuteAttack(BattlePokemon attackerPokemon, BattlePokemon defenderPokemon, PokemonSkillInfo skill)
        {
            if (skill == null || skill.CurrentPP <= 0)
            {
                return;
            }

            PokemonData attacker = attackerPokemon.PokemonData.Stats;
            PokemonData defender = defenderPokemon.PokemonData.Stats;

            BattleDamageCalculator calculator = GameEntry.GetComponent<BattleDamageCalculator>();

            if (skill.Power > 0 && calculator == null)
            {
                Log.Error("BattleDamageCalculator를 찾을 수 없습니다.");

                return;
            }

            // 기술의 PP 차감
            skill.CurrentPP--;

            Log.Info($"{attacker.Name}의 {skill.Name}");

            // 기술 사용 메시지 출력
            AddBattleMessage($"{attacker.Name}의 {skill.Name}");

            // 위력이 0인 기술도 메시지 표시 후 다음 차례로 전환
            if (skill.Power <= 0)
            {
                return;
            }

            // 공격 동작이 상대에게 닿을 때 명중 여부와 피해 처리
            attackerPokemon.PlayAttack(defenderPokemon, () => ApplyAttackDamage(attacker, defender, skill, calculator));
        }

        private void ApplyAttackDamage(PokemonData attacker, PokemonData defender, PokemonSkillInfo skill, BattleDamageCalculator calculator)
        {
            // 명중 여부 판정
            bool isHit = calculator.IsHit(skill.Accuracy);

            if (isHit != true)
            {
                Log.Info("공격이 빗나갔습니다.");

                return;
            }

            // 데미지 계산
            float typeMultiplier = 0f;

            int previousHP = defender.CurrentHP;
            int calculatedDamage = calculator.CalculateDamage(attacker, defender, skill, out typeMultiplier);

            // 데미지 적용
            defender.SetHP(previousHP - calculatedDamage);

            int damage = previousHP - defender.CurrentHP;

            Log.Info($"{defender.Name}에게 {damage} 데미지");
            Log.Info($"{defender} HP : {defender.CurrentHP}/{defender.MaxHP}");

            // 타입 상성에 따른 메시지 출력
            if (typeMultiplier == 0f)
            {
                AddBattleMessage($"{defender.Name}에게는 효과가 없는 것 같다...");
            }
            else if (typeMultiplier > 1f)
            {
                AddBattleMessage("효과가 굉장했다!");
            }
            else if (typeMultiplier < 1f)
            {
                AddBattleMessage("효과가 별로인 듯하다...");
            }
        }

        // 전투 메시지를 BattleUI에 전달
        private void AddBattleMessage(string message)
        {
            BattleUI battleUI = mUIComponent.GetUIForm(mBattleUISerialId)?.Logic as BattleUI;

            if (battleUI == null)
            {
                return;
            }

            battleUI.AddBattleMessage(message);
        }

        // 아군과 적군 포켓몬의 기절 여부 확인
        private bool CheckFaintedPokemon(PokemonData playerStats, PokemonData enemyStats)
        {
            if (enemyStats.CurrentHP <= 0)
            {
                mBattleState = EBattleStateType.BattleEndPending;

                AddBattleMessage($"{enemyStats.Name}은(는) 쓰러졌다!");

                Log.Info("전투 승리");

                return true;
            }
            else if (playerStats.CurrentHP <= 0)
            {
                mBattleState = EBattleStateType.BattleEndPending;

                AddBattleMessage($"{playerStats.Name}은(는) 쓰러졌다!");

                Log.Info("전투 패배");

                return true;
            }

            return false;
        }

        private void CompleteBattleTurn()
        {
            mSelectedPlayerSkill = null;

            // 전투 행동 대기 시간 초기화
            mNextBattleActionTime = 0f;

            mBattleState = EBattleStateType.WaitingForCommand;

            Log.Info("전투 턴 종료");
        }
    }
}
