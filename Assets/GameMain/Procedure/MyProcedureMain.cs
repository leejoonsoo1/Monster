using GameFramework.Procedure;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering.VirtualTexturing;
using UnityGameFramework.Runtime;
using GameFramework.Event;

// 프로시저가 사용하는 FSM 타입의 별칭
using ProcedureOwner =
    GameFramework.Fsm.IFsm<GameFramework.Procedure.IProcedureManager>;

namespace Monster
{
    // MyProcedureMain의 역할은 게임의 메인 플레이 상태를 관리하는 프로시저(Procedure)
    public class MyProcedureMain : MyProcedureBase
    {
        // Main 프로시저가 관리할 실제 Unity 씬
        private const string mMainSceneAssetName = "Assets/Scenes/MainScenes.unity";

        // UGF 이벤트를 관리하는 컴포넌트
        private EventComponent mEventComponent = null;

        // UGF 씬 로드 및 언로드를 관리하는 컴포넌트
        private SceneComponent mSceneComponent = null;

        // 실제 RPG 게임의 로직을 관리하는 객체
        private RPGGame mGame = null;

        // Main 씬의 로드 완료 여부
        private bool mSceneLoaded = false;

        // RPGGame.Initialize()가 실행되었는지 여부
        private bool mGameInitialized = false;

        // OnInit is called when the procedure is initialized.
        protected override void OnInit(ProcedureOwner procedureOwner)
        {
            base.OnInit(procedureOwner);

            //mPlayer.Initialize();
        }

        // <summary>
        // MyProcedureMain 진입 시 한 번 호출
        // 필요한 컴포넌트를 가져오고 Main 씬 로드
        // </summary>
        protected override void OnEnter(ProcedureOwner procedureOwner)
        {
            base.OnEnter(procedureOwner);

            Log.Info("ProcedureMain: Enter");

            // 프로시저 재진입에 대비해 상태 초기화
            mSceneLoaded        = false;
            mGameInitialized    = false;
            mGame               = null;

            // 현재 GameFramework 오브젝트에서 필요한 컴포넌트 조회
            mEventComponent = GameEntry.GetComponent<EventComponent>();
            mSceneComponent = GameEntry.GetComponent<SceneComponent>();

            // EventComponent가 없으면 씬 로드 완료 이벤트 수신 불가
            if (mEventComponent == null)
            {
                Log.Error("EventComponent가 GameFramework 오브젝트에 없습니다.");

                return;
            }

            // SceneComponent가 없으면 UGF 방식으로 씬 로드 불가
            if (mSceneComponent == null)
            {
                Log.Error("SceneComponent가 GameFramework 오브젝트에 없습니다.");

                return;
            }

            // Main 씬 로드 성공 이벤트 등록
            mEventComponent.Subscribe(LoadSceneSuccessEventArgs.EventId, OnLoadSceneSuccess);

            // Main 씬 로드 실패 이벤트 등록
            mEventComponent.Subscribe(LoadSceneFailureEventArgs.EventId, OnLoadSceneFailure);

            // Main 씬이 이미 로드되어 있다면 재로드 생략
            if (mSceneComponent.SceneIsLoaded(mMainSceneAssetName))
            {
                Log.Info("Main Scene은 이미 로드되어 있습니다.");

                mSceneLoaded = true;

                InitializeGame();
                return;
            }

            // Main 씬 로드
            mSceneComponent.LoadScene(mMainSceneAssetName);
        }

        // <summary>
        // MyProcedureMain이 활성화된 동안 매 프레임 호출
        // 플레이어 입력 처리나 게임 상태 갱신에 사용
        // </summary>
        protected override void OnUpdate(ProcedureOwner procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            // Main 씬 로드가 끝날 때까지 게임 로직 처리 보류
            if (mSceneLoaded != true)
            {
                return;
            }

            // 테스트용 C키를 누르면 Battle로 전환
            //if (Input.GetKeyDown(KeyCode.C) == true)
            //{
            //    if (mGame != null)
            //    {
            //        mGame.RequestBattle();
            //    }
            //}

            if (mGame != null && mGame.IsBattleRequested)
            {
                mGame.ClearBattleRequest();

                Log.Info("MyProcedureMain -> MyProcedureBattle");

                // Main Procedure에서 Battle Procedure로 전환
                ChangeState<MyProcedureBattle>(procedureOwner);

                return;
            }
        }

        // <summary>
        // MyProcedureMain에서 빠져나갈 때 호출
        // 이벤트 구독 해제 후 Main 씬 언로드
        // </summary>
        protected override void OnLeave(ProcedureOwner procedureOwner, bool isShutdown)
        {
            Log.Info("MyProcedureMain : Leave");

            // Main Scene 관련 이벤트 구독 해제
            if (mEventComponent != null)
            {
                // Main Scene Load 성공 이벤트 구독 해제
                mEventComponent.Unsubscribe(LoadSceneSuccessEventArgs.EventId, OnLoadSceneSuccess);

                // Main Scene Load 실패 이벤트 구독 해제
                mEventComponent.Unsubscribe(LoadSceneFailureEventArgs.EventId, OnLoadSceneFailure);
            }

            // RPGGame에서 생생한 Player / Map Entity와
            // 등록했던 이벤트 및 Manager 먼저 정리
            if (mGame != null)
            {
                mGame.ShutdownField();
            }

            // 게임 자체가 종료되는 상황이 아니라면
            // 현재 Main Scene 언로드
            if (isShutdown != true && 
                mSceneComponent != null && 
                mSceneComponent.SceneIsLoaded(mMainSceneAssetName) == true)
            {
                Log.Info("Main Scene Unload");

                mSceneComponent.UnloadScene(mMainSceneAssetName);
            }

            // 사용하던 객체와 상태 초기화
            mSceneLoaded        = false;
            mGameInitialized    = false;

            // Component 참조 초기화
            mEventComponent     = null;
            mSceneComponent     = null;

            // 부모 Procedure의 OnLeave 호출
            base.OnLeave(procedureOwner, isShutdown);
        }

        // OnDestroy is called when the procedure is destroyed.
        protected override void OnDestroy(ProcedureOwner procedureOwner)
        {
            base.OnDestroy(procedureOwner);
        }

        // 네이티브 대화상자 사용 여부
        public override bool UseNativeDialog => false;


        // <summary>
        // UGF에서 씬 로드 성공 시 호출
        // Main 씬의 로드 이벤트인지 확인한 뒤 게임 초기화
        // </summary>
        private void OnLoadSceneSuccess(object sender, GameEventArgs eventArgs)
        {
            // 씬 로드 성공 이벤트 데이터로 형변환
            LoadSceneSuccessEventArgs ne =
                eventArgs as LoadSceneSuccessEventArgs;

            // 이벤트 형변환 실패 시 처리 생략
            if (ne == null)
            {
                return;
            }

            // Main 씬 이외의 씬에서 발생한 실패 이벤트 무시
            if (ne.SceneAssetName != mMainSceneAssetName)
            {
                return;
            }

            Log.Info("Main Scene Load Success");

            // Main 씬 로드 성공 기록
            mSceneLoaded = true;

            // Main 씬 로드 완료 후 RPGGame 초기화
            InitializeGame();
        }


        // <summary>
        // UGF에서 씬 로드 실패 시 호출
        // Main 씬 로드 실패 시 오류 내용 출력
        // </summary>
        private void OnLoadSceneFailure(object sender, GameEventArgs eventArgs)
        {
            LoadSceneFailureEventArgs ne = eventArgs as LoadSceneFailureEventArgs;

            // 이벤트 형변환 실패 시 처리 생략
            if (ne == null)
            {
                return;
            }

            if (ne.SceneAssetName != mMainSceneAssetName)
            {
                return;
            }

            Log.Error("Main Scene Load Failure: {0}", ne.ErrorMessage);
        }

        // <summary>
        // RPGGame 객체 생성 후 게임 초기화
        // 중복 실행을 막기 위해 한 번만 호출
        // </summary>
        private void InitializeGame()
        {
            // 이미 초기화했다면 재실행 생략
            if (mGameInitialized)
            {
                return;
            }

            // Main 씬이 준비되지 않았다면 초기화 보류
            if (mSceneLoaded != true)
            {
                return;
            }

            // Initialize 중복 실행 방지
            mGameInitialized = true;

            // 실제 RPG 게임 객체 생성
            mGame = new RPGGame();

            if (mGame == null)
            {
                Log.Error("RPGGame 객체 생성에 실패했습니다.");

                return;
            }

            // 이벤트 등록과 플레이어 생성을 포함한 게임 초기화
            mGame.Initialize();
         }
    }
}