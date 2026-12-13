using GameFramework.Entity;
using GameFramework.Event;
using GameFramework.UI;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityGameFramework.Runtime;

using ShowEntitySuccessEventArgs = UnityGameFramework.Runtime.ShowEntitySuccessEventArgs;
using ShowEntityFailureEventArgs = UnityGameFramework.Runtime.ShowEntityFailureEventArgs;

namespace Monster
{
    public class RPGGame : GameBase
    {
        public static RPGGame Instance { get; private set; }

        private Grid mGrid;
        private Player mPlayer;

        private string mAssetPath             = "Player";
        private const string mPlayerGroupName = "Player";
        
        private string mMapAssetPath       = "Map";
        private const string mMapGroupName = "Map";

        // 현재 지역에 맞는 Battle Background 관리
        private string mBattleMapName = "Route";
 
        // UGF에서 생성한 Entity를 나중에 제거하기 위한 ID 저장
        private int mPlayerEntityId = 0;
        private int mMapEntityId    = 0;

        private TilemapManager mTilemapManager;
        private EnCounterManager mEncounterManager;

        // 맵별 Battle Background 관리
        private BattleBackgroundManager mBattleBackgroundManager;

        // 현재 Player가 위치한 Map 이름
        private string mCurrentMapName;
        private bool mBattleRequested = false;

        // Main Scene 재진입 시에도 데이터베이스 유지
        private static PokemonDatabase mSharedPokemonDatabase;
        
        // 필드와 전투 씬 간 이동 시에도 소지 포켓몬 정보 유지
        private static PokemonPartyManager mSharedPokemonPartyManager;

        private static bool mStarterPartyInitialized = false;

        // 씬 변경 시에도 아이템 데이터베이스 유지
        private static ItemDatabase mSharedItemDatabase;

        // 씬 변경 시에도 플레이어의 소지 아이템 유지
        private static BagManager mSharedBagManager;

        // 초기 소지 아이템의 중복 등록 방지
        private static bool mStarterBagInitialized = false;

        public TilemapManager TilemapManager
        {
            get
            {
                return mTilemapManager;
            }
        }
        
        public EnCounterManager EncounterManager
        {
            get
            {
                return mEncounterManager;
            }
        }

        public BattleBackgroundManager BattleBackgroundManager
        {
            get
            {
                return mBattleBackgroundManager;
            }
        }

        public string BattleMapName
        {
            get
            {
                return mBattleMapName;
            }
        }

        public string CurrentMapName
        {
            get
            {
                return mMapAssetPath;
            }
        }

        public bool IsBattleRequested
        {
            get
            {
                return mBattleRequested;
            }
        }

        // 다른 클래스에서 포켓몬 데이터베이스 조회
        public PokemonDatabase PokemonDatabase
        {
            get { return mSharedPokemonDatabase; }
        }


        // 외부 클래스에서 플레이어 파티 조회
        public PokemonPartyManager PokemonPartyManager
        {
            get { return mSharedPokemonPartyManager; }
        }

        // <summary>
        // Scene 변경 시에도 유지할 Player의 Runtime Data
        // </summary>
        public static PlayerRuntimeData RuntimePlayerData
        {
            get;
            private set;
        } = new PlayerRuntimeData();

        // private EntityComponent entityComponent;
        public override EGameMode GameMode
        {
            get { return EGameMode.RPG; }
        }

        // 외부 클래스에서 아이템 데이터베이스 조회
        public ItemDatabase ItemDatabase
        {
            get
            {
                return mSharedItemDatabase;
            }
        }

        // 외부 클래스에서 플레이어의 가방 조회
        public BagManager BagManager
        {
            get { return mSharedBagManager; }
        }

        public override void Initialize()
        {
            base.Initialize();
            Instance = this;

            // 파티는 최초 한 번만 생성
            if (mSharedPokemonPartyManager == null)
            {
                mSharedPokemonPartyManager = new PokemonPartyManager();
            }

            // 포켓몬 데이터베이스는 최초 한 번만 생성
            if (mSharedPokemonDatabase == null)
            {
                mSharedPokemonDatabase = new PokemonDatabase();

                mSharedPokemonDatabase.Loaded += OnPokemonDatabaseLoaded;
            }

            // 게임 시작 시 포켓몬 JSON 데이터 로드
            // 로딩 중이거나 이미 완료된 경우 중복 로드 방지
            mSharedPokemonDatabase.Initialize();

            // 아이템 데이터베이스 초기화
            InitializeItemDatabase();

            // JSON 로딩이 이미 완료된 경우 파티 초기화 여부 확인
            if (mSharedPokemonDatabase.mIsLoaded == true)
            {
                InitializeStarterParty();
            }

            mBattleBackgroundManager = new BattleBackgroundManager();
            mBattleBackgroundManager.Initialize();

            EventComponent eventComponent = GameEntry.GetComponent<EventComponent>();

            if (eventComponent == null)
            {
                Log.Error("EventComponent를 찾을 수 없습니다.");
                
                return;
            }

            eventComponent.Subscribe(ShowEntitySuccessEventArgs.EventId, OnShowEntitySuccess);
            eventComponent.Subscribe(ShowEntityFailureEventArgs.EventId, OnShowEntityFailure);

            SpawnMap(mMapAssetPath, Vector3.zero);
        }

        // 아이템 데이터베이스 생성 및 초기화
        private void InitializeItemDatabase()
        {
            // 씬 변경 시에도 기존 데이터베이스 유지
            if (mSharedItemDatabase == null)
            {
                mSharedItemDatabase = new ItemDatabase();

                // 아이템 데이터베이스 로딩 완료 이벤트 등록
                mSharedItemDatabase.mLoaded += OnItemDatabaseLoaded;
            }

            // 플레이어의 가방은 최초 한 번만 생성
            if (mSharedBagManager == null)
            {
                mSharedBagManager = new BagManager(mSharedItemDatabase);
            }

            mSharedItemDatabase.Initialize();

            // 로딩이 이미 완료된 경우 초기 가방 확인
            if (mSharedItemDatabase.mIsLoaded == true)
            {
                InitializeStarterBag();
            }
        }

        // 아이템 데이터베이스의 JSON 로딩 완료 시 호출
        private static void OnItemDatabaseLoaded()
        {
            Log.Info("RPGGame : ItemDatabase 로딩 완료");

            InitializeStarterBag();
        }

        // 플레이어의 초기 소지 아이템 등록
        private static void InitializeStarterBag()
        {
            if (mSharedItemDatabase == null || mSharedBagManager == null)
            {
                return;
            }

            if (mSharedItemDatabase.mIsLoaded != true)
            {
                return;
            }

            // 초기 소지 아이템의 중복 등록 방지
            if (mStarterBagInitialized == true)
            {
                return;
            }

            // 도구
            mSharedBagManager.AddItem(1001, 3);
            mSharedBagManager.AddItem(1002, 3);

            // 회복약
            mSharedBagManager.AddItem(2001, 10);
            mSharedBagManager.AddItem(2002, 5);

            // 몬스터볼
            mSharedBagManager.AddItem(3001, 10);
            mSharedBagManager.AddItem(3002, 5);

            // 기술머신
            mSharedBagManager.AddItem(4001, 10);
            mSharedBagManager.AddItem(4002, 5);

            // 나무열매
            mSharedBagManager.AddItem(5001, 10);
            mSharedBagManager.AddItem(5002, 5);

            // 중요한 물건
            mSharedBagManager.AddItem(6001, 1);
            mSharedBagManager.AddItem(6002, 1);

            mStarterBagInitialized = true;

            Log.Info($"RPGGame : 초기 가방 등록 완료, 아이템 종류 = {mSharedBagManager.Count}");
        }

        // PokemonDatabase의 JSON 로딩 완료 시 호출
        private static void OnPokemonDatabaseLoaded()
        {
            Log.Info("RPGGame : PokeomonDatabase 로딩 완료");

            // 데이터베이스 준비 완료 후 파티 초기화
            InitializeStarterParty();
        }

        // 데이터베이스에 등록된 포켓몬을 개별 데이터로 복사한 뒤 파티에 추가
        private static void InitializeStarterParty()
        {
            // 데이터베이스와 파티의 생성 여부 확인
            if (mSharedPokemonDatabase == null || mSharedPokemonPartyManager == null)
            {
                return;
            }

            // JSON 로딩이 끝나지 않은 경우 초기화 생략
            if (mSharedPokemonDatabase.mIsLoaded != true)
            {
                return;
            }

            // 파티가 이미 초기화된 경우 중복 등록 방지
            if (mStarterPartyInitialized == true)
            {
                return;
            }

            if (mSharedPokemonPartyManager.Count > 0)
            {
                mStarterPartyInitialized = true;

                Log.Info($"RPGGame : 기존 파티 유지, 소지 포켓몬 수 = {mSharedPokemonPartyManager.Count}");

                return;
            }

            // 초기 소지 포켓몬의 도감 번호 설정
            int[] starterPokemonIds = new int[]
            {
                25,
                133,
                25,
                133,
                25,
                133
            };

            // 초기 파티에 등록할 개별 포켓몬 데이터
            PokemonData[] starterPokemon = new PokemonData[starterPokemonIds.Length];

            // 데이터베이스에서 포켓몬 정보 조회 후 개별 데이터 생성
            for (int index = 0; index < starterPokemonIds.Length; index++)
            {
                int pokemonId = starterPokemonIds[index];

                PokemonInfo pokemonInfo = mSharedPokemonDatabase.GetPokemonInfo(pokemonId);

                if (pokemonInfo == null)
                {
                    Log.Error($"RPGGame : 포켓몬 정보를 찾을 수 없습니다. ID = {pokemonId}");

                    return;
                }

                starterPokemon[index] = new PokemonData(pokemonInfo);
            }
            
            // 생성한 포켓몬을 플레이어 파티에 등록
            foreach (PokemonData pokemonData in starterPokemon)
            {
                bool isAdded = mSharedPokemonPartyManager.AddPokemon(pokemonData);

                if (isAdded != true)
                {
                    Log.Error($"RPGGame : 파티 등록 실패 - {pokemonData.Name}");

                    return;
                }

                Log.Info($"RPGGame : 파티 등록 - {pokemonData.Name}");
            }

            mStarterPartyInitialized = true;

            Log.Info($"RPGGame : 현재 소지 포켓몬 수 = {mSharedPokemonPartyManager.Count}");
        }

        public override void Shutdown()
        {
            EventComponent eventComponent = GameEntry.GetComponent<EventComponent>();

            if(eventComponent != null)
            {
                eventComponent.Unsubscribe(ShowEntitySuccessEventArgs.EventId,
                    OnShowEntitySuccess);

                eventComponent.Unsubscribe(ShowEntityFailureEventArgs.EventId,
                    OnShowEntityFailure);
            }

            // 생성한 Player와 Map Entity 제거
            EntityComponent entityComponent = GameEntry.GetComponent<EntityComponent>();

            if (entityComponent != null)
            {
                if (mPlayerEntityId > 0 &&
                    entityComponent.HasEntity(mPlayerEntityId) == true)
                {
                    entityComponent.HideEntity(mPlayerEntityId);
                }

                if (mMapEntityId > 0 &&
                    entityComponent.HasEntity(mMapEntityId) == true)
                {
                    entityComponent.HideEntity(mMapEntityId);
                }
            }

            // Entity ID 초기화
            mPlayerEntityId = 0;
            mMapEntityId    = 0;

            // Battle Background Manager 정리
            if (mBattleBackgroundManager != null)
            {
                mBattleBackgroundManager.Shutdown();
                mBattleBackgroundManager = null;
            }

            // BattleBackgroundManager 내부 데이터부터 정리
            if (mEncounterManager != null)
            {
                mEncounterManager.Shutdown();
                mEncounterManager = null;
            }

            // Tilemap Manager 정리
            if (mTilemapManager != null)
            {
                mTilemapManager.Shutdown();
                mTilemapManager = null;
            }

            mPlayer = null;
            mGrid   = null;

            mBattleRequested = false;

            if (Instance == this)
            {
                Instance = null;
            }

            base.Shutdown();
        }

        private void SpawnMap(string assetPath, Vector3 position)
        {
            // 생성할 Map의 이름을 현재 Map 이름으로 저장
            mMapAssetPath = assetPath;

            int id = EntitySerialId.Next();

            mMapEntityId = id;

            EntityComponent entityComponent = GameEntry.GetComponent<EntityComponent>();

            if (entityComponent == null)
            {
                Log.Error("EntityComponent 를 찾을 수 없습니다.");

                return;
            }

            entityComponent.ShowEntity(
                id,                             
                typeof(MapEntity),                                   // 실행할 EntityLogic
                assetPath,                                           // "Map" 프리팹 Addressable 이름
                mMapGroupName,                                       // Entity Group 이름
                new MapData(id, 1, position, Quaternion.identity));  // MapEntity.OnShow로 전달
        }

        private void SpawnCharacter(string assetPath, Vector3 position, Vector2 direction)
        {
            int id = EntitySerialId.Next();

            mPlayerEntityId = id;

            EntityComponent entityComponent = GameEntry.GetComponent<EntityComponent>();

            if (entityComponent == null)
            {
                Log.Error("EntityComponent를 찾을 수 없습니다.");

                return;
            }

            // typeof로 지정한 스크립트 연결
            entityComponent.ShowEntity(
                id,
                typeof(Player),
                assetPath,
                mPlayerGroupName,
                new PlayerData(id, 1, position, direction));
        }

        protected override void OnShowEntitySuccess(object sender, GameEventArgs gEvent)
        {
            base.OnShowEntitySuccess(sender, gEvent);

            ShowEntitySuccessEventArgs args = (ShowEntitySuccessEventArgs) gEvent;

            if (args.Entity == null)
            {
                Log.Error("RPGGame : 생성된 Entity가 null입니다.");

                return;
            }

            string entityGroupName = args.Entity.EntityGroup.Name;

            if (entityGroupName == mMapGroupName)
            {
                InitializeMap(args);

                return;
            }

            if (entityGroupName == mPlayerGroupName)
            {

                InitializePlayer(args);

                return;
            }
        }

        private void InitializeMap(ShowEntitySuccessEventArgs args)
        {
            // 방금 생성한 Map Entity 안에서 Grid 검색
            mGrid = args.Entity.GetComponentInChildren<Grid>(true);

            if (mGrid == null)
            {
                Log.Error("RPGGame : Map Entity 안에서 Grid를 찾지 못했습니다.");

                return;
            }

            Log.Info("RPGGame : Grid 찾기 성공");

            // Grid 아래의 모든 Tilemap 조회
            Tilemap[] tilemaps = mGrid.GetComponentsInChildren<Tilemap>(true);

            if (tilemaps == null || tilemaps.Length == 0)
            {
                Log.Error("RPGGame : Grid 아래에서 Tilemap을 찾지 못했습니다.");

                return;
            }

            Log.Info($"RPGGame : Tilemap 개수 = {tilemaps.Length}");


            // =========================================
            // TilemapManager 생성
            // =========================================

            // TilemapManager는 MonoBehaviour가 아니므로
            // FindAnyObjectByType 없이 직접 생성
            mTilemapManager = new TilemapManager();

            // Map 안에서 찾은 Tilemap 전달
            mTilemapManager.Initialize(tilemaps);

            Log.Info("RPGGame : TilemapManager Initialize Success");

            // =========================================
            // EnCounterManager 생성
            // =========================================

            mEncounterManager = new EnCounterManager();

            // EncounterManager가 Tilemap 정보를 사용할 수 있도록
            // TilemapManager 전달
            mEncounterManager.Initialize(mTilemapManager);

            Log.Info("RPGGame : EnCounterManager Initialize Success");

            // =========================================
            // Map 관련 초기화가 모두 끝난 다음
            // Player 생성
            // =========================================

            // 게임을 처음 시작할 때 사용할 기본 위치
            Vector3 spawnPosition = new Vector3(0f, 0f, 10f);

            // 게임을 처음 시작할 때 바라볼 기본 방향
            Vector2 spawnDirecion = Vector2.down;

            // Battle Scene으로 넘어가기 전에 저장했던
            // Player의 필드 정보 유무 확인
            if (RuntimePlayerData.mHasSavedFieldState)
            {
                // 저장된 Grid Cell의 중앙 좌표 계산
                Vector3 savedCellCenter = mGrid.GetCellCenterWorld(RuntimePlayerData.mCellPosition);

                // 저장된 셀의 중앙을 Player 생성 위치로 사용
                spawnPosition = savedCellCenter;

                // 저장 당시 Player가 바라보던 방향도 복원
                spawnDirecion = RuntimePlayerData.mDirection;

                Log.Info($"RPGGame : Player Runtime Load - " +
                    $"Cell = {RuntimePlayerData.mCellPosition}," +
                    $"Direction = {RuntimePlayerData.mDirection}");
            }

            SpawnCharacter(mAssetPath, spawnPosition, spawnDirecion);
        }

        // =========================================
        // Player 초기화
        // =========================================
        private void InitializePlayer(ShowEntitySuccessEventArgs args)
        {
            mPlayer = args.Entity.GetComponent<Player>();

            if (mPlayer == null)
            {
                Log.Warning("RPGGame : Player Component를 찾지 못했습니다.");

                return;
            }

            Log.Info("RPGGame : Player Component 찾기 성공");

            // =========================================
            // Camera 연결
            // =========================================
            Camera mainCamera = Camera.main;

            if (mainCamera == null)
            {
                Log.Warning("RPGGame : Main Camera를 찾을 수 없습니다.");

                return;
            }

            CameraFollow cameraFollow = mainCamera.GetComponent<CameraFollow>();

            if (cameraFollow == null)
            {
                Log.Warning("RPGGame : CameraFollow Component를 찾을 수 없습니다.");

                return;
            }

            // 생성된 Player를 카메라 Target으로 설정
            cameraFollow.mTarget = mPlayer.transform;

            Log.Info("RPGGame : Camera Target Setting Success");
        }
        
        protected override void OnShowEntityFailure(object sender, GameEventArgs gEvent)
        {
            var vEvent = (ShowEntityFailureEventArgs)gEvent;

            Log.Warning("Show entity failure: {0}", vEvent.ErrorMessage);
        }

        // <summary>
        // 필드에서 랜덤 인카운터 발생 시 호출
        // </summary>
        public void RequestBattle()
        {
            if (mBattleRequested == true)
            {
                return;
            }

            Log.Info("RPGGame : Battle Encounter");

            mBattleRequested = true;
        }

        // <summary>
        // Battle 전환 요청 초기화
        // <summary>
        public void ClearBattleRequest()
        {
            mBattleRequested = false;
        }

        public void ShutdownField()
        {
            // Entity 제거 전 복귀할 셀과 바라보는 방향 저장
            if (mPlayer != null && mGrid != null)
            {
                RuntimePlayerData.SaveFieldState(
                    mGrid.WorldToCell(mPlayer.transform.position), mPlayer.mMoveDirection);
            }

            // 복귀 후 새 RPGGame만 Entity 생성 이벤트를 처리하도록 기존 구독 해제
            EventComponent eventComponent = GameEntry.GetComponent<EventComponent>();

            if (eventComponent != null)
            {
                if (eventComponent.Check(ShowEntitySuccessEventArgs.EventId, OnShowEntitySuccess))
                {
                    eventComponent.Unsubscribe(ShowEntitySuccessEventArgs.EventId, OnShowEntitySuccess);
                }

                if (eventComponent.Check(ShowEntityFailureEventArgs.EventId, OnShowEntityFailure))
                {
                    eventComponent.Unsubscribe(ShowEntityFailureEventArgs.EventId, OnShowEntityFailure);
                }
            }

            // GameFramework의 EntityComponent 조회
            // 현재 필드에 생성된 Entity 정리에 사용
            EntityComponent entityComponent = GameEntry.GetComponent<EntityComponent>();

            // EntityComponent가 없다면
            // Player와 Map Entity를 제거할 수 없으므로 종료
            if (entityComponent == null)
            {
                Log.Error("RPGGame : EntityComponent를 찾을 수 없습니다.");

                return;
            }

            // Battle로 넘어가는 시점에는
            // 현재 필드에 로드된 모든 Entity 숨김
            // 현재 프로젝트에서는 Main 필드에서
            // Player와 Map Entity를 UGF EntityComponent로 생성하고 있으므로
            // 두 Entity를 모두 정리하기 위해 전체 Hide 사용
            entityComponent.HideAllLoadedEntities();

            Log.Info("RPGGame : Field Entity 전체 제거 요청");

            // 저장해 둔 Player Entity Id 초기화
            mPlayerEntityId = 0;

            // 저장해 둔 Map Entity Id 초기화
            mMapEntityId = 0;

            // 필드에서 사용하던 EncounterManager 정리
            if (mEncounterManager != null)
            {
                mEncounterManager.Shutdown();
                mEncounterManager = null;
            }

            // 필드에서 사용하던 TilemapManager 정리
            if (mTilemapManager != null)
            {
                mTilemapManager.Shutdown();
                mTilemapManager = null;                
            }

            // 현재 Player 참조 초기화
            mPlayer = null;

            // 현재 Grid 참조 초기화
            mGrid   = null;

            // Battle 전환 요청 상태 초기화
            mBattleRequested = false;


            Log.Info("RPGGame : Field Shutdown Complete");
        }
    }
}