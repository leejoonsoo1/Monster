using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor.AI;
using UnityEngine;
using UnityEngine.XR;
using UnityGameFramework.Runtime;
using static Monster.TilemapManager;

namespace Monster
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class Player : TargetTableObject
    {
        [Header("이동설정")]
        public float mSpeed = 9f;

        [Header("절벽 점프 설정")]
        // 점프 시작부터 착지까지 걸리는 시간(초)
        [SerializeField, Min(0.02f)] private float mJumpDuration = 0.35f;
        // 점프 중 캐릭터 그림이 바닥에서 떠오르는 최대 높이
        [SerializeField, Min(0f)] private float mJumpHeight = 0.6f;

        // Animator와 SpriteRenderer가 있는 자식 오브젝트
        [SerializeField] private Transform mVisual;
        // 점프가 끝난 뒤 캐릭터 그림을 되돌릴 위치
        private Vector3 mVisualRestPosition;

        private Rigidbody2D mRigidbody2D;
        private PlayerData  mPlayerData;
        private Animator    mAnimator;

        // 셀 좌표와 셀 중앙을 계산할 기준 Grid
        private Grid mGrid;
        private TilemapManager mTilemapManager;

        // 현재 한 칸 이동 진행 여부
        private bool mIsMoving = false;

        // Player의 현재 상태
        private PlayerState mCurrentState;

        // 코루틴 제어 변수
        private Coroutine mMoveCoroutine;

        private int mMoveVersion = 0;

        private Vector2 mTargetPosition;

        // Player의 대기 상태
        public PlayerIdleState IdleState { get; private set; }

        // Player의 이동 상태
        public PlayerMoveState MoveState { get; private set; }

        // Idle 상태에서 입력받은 이동 방향을 
        // Move 상태에서 사용하기 위해 보관
        public Vector2 mMoveDirection { get; set; }

        // MoveState에서 이동 완료 여부를 확인하는 프로퍼티
        public bool IsMoving => mIsMoving;

        protected internal override void OnShow(object userData)
        {
            base.OnShow(userData);

            mPlayerData     = userData as PlayerData;
            mAnimator       = GetComponentInChildren<Animator>();
            mRigidbody2D    = GetComponent<Rigidbody2D>();

            // 본체가 연결된 경우 카메라와 충돌 범위도 함께 움직이므로 연결 해제
            if (mVisual == transform)
            {
                mVisual = null;
            }

            // Visual이 연결되지 않은 경우 Animator가 붙은 자식 오브젝트 사용
            if (mVisual == null && mAnimator != null && mAnimator.transform != transform)
            {
                mVisual = mAnimator.transform;
            }

            // 착지 시 복원할 캐릭터 그림의 기본 위치 저장
            if (mVisual != null)
            {
                mVisualRestPosition = mVisual.localPosition;
            }

            if (mPlayerData == null)
            {
                Log.Warning("PlayerData Invalid");

                return;
            }

            if (mRigidbody2D == null)
            {
                Log.Warning("RIgidbody2D가 없습니다.");

                return;
            }

            // 현재 씬에서 Grid 컴포넌트 검색
            mGrid = Object.FindAnyObjectByType<Grid>();

            if (mGrid == null)
            {
                Log.Warning("Grid를 찾을 수 없습니다.");

                return;
            }

            // 현재 씬의 TilemapManager 조회
            mTilemapManager = RPGGame.Instance.TilemapManager;

            if (mTilemapManager == null)
            {
                Log.Warning("TilemapManager를 찾을 수 없습니다.");

                return;
            }

            // 스폰 위치가 속한 셀 계산
            Vector3Int spawnCell = mGrid.WorldToCell(mPlayerData.Position);

            // 스폰 셀의 중앙 좌표 조회
            Vector3 spawnCenter = mGrid.GetCellCenterWorld(spawnCell);

            // 셀 중앙에 플레이어 생성
            transform.position = new Vector3(spawnCenter.x, spawnCenter.y, transform.position.z);

            // Rigidbody2D의 위치도 셀 중앙에 맞춰 설정
            mRigidbody2D.position = new Vector2(spawnCenter.x, spawnCenter.y);

            // PlayerData로 전달받은 방향을
            // 현재 Player의 이동 방향으로 저장
            mMoveDirection = mPlayerData.Direction;

            // Animator에도 방향을 전달해
            // 캐릭터가 저장된 방향을 바라보도록 설정
            SetDirectionAnimation(mMoveDirection);

            // 생성 시 이동 상태 초기화
            mIsMoving = false;

            // Player가 사용할 상태 객체 생성
            IdleState = new PlayerIdleState(this);
            MoveState = new PlayerMoveState(this);

            // Player 생성 직후 Idle 상태로 시작
            ChangeState(IdleState);
        }

        // <summary>
        // Player 회수 시 진행 중인 이동 취소 및 캐릭터 그림의 위치 복원
        // </summary>
        protected internal override void OnHide(bool isShutdown, object userData)
        {
            // 이동 번호를 변경해 이전 이동 코루틴의 착지 처리 방지
            mMoveVersion++;
            mIsMoving = false;
            ResetJumpVisual();
            base.OnHide(isShutdown, userData);
        }

        protected internal override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (mRigidbody2D == null)
            {
                return;
            }

            if (mGrid == null)
            {
                return;
            }

            // Battle 전환을 기다리는 동안에는
            // 추가 이동 입력 무시
            if (RPGGame.Instance != null &&
                RPGGame.Instance.IsBattleRequested)
            {
                return;
            }

            // Player가 직접 입력과 이동 상태를 처리하지 않고
            // 현재 State가 직접 행동 처리
            mCurrentState?.Update();
        }

        // <summary>
        // Player의 현재 State 변경
        // </summary>
        public void ChangeState(PlayerState newState)
        {
            if (newState == null)
            {
                return;
            }

            // 기존 상태 종료
            mCurrentState?.Exit();

            // 새 상태를 현재 상태로 설정
            mCurrentState = newState;

            // 새 상태 진입
            mCurrentState.Enter();
        }

        // <summary>
        // 현재 눌린 방향키를 확인해 이동 방향 반환
        // </summary>
        public Vector2 GetMoveDirection()
        {
            if (Input.GetKey(KeyCode.UpArrow))
            {
                return Vector2.up;
            }

            if (Input.GetKey(KeyCode.DownArrow))
            {
                return Vector2.down;
            }

            if (Input.GetKey(KeyCode.LeftArrow))
            {
                return Vector2.left;
            }

            if (Input.GetKey(KeyCode.RightArrow))
            {
                return Vector2.right;
            }

            return Vector2.zero;
        }

        // <summary>
        // 현재 저장된 MoveDirection을 이용하여
        // 바로 앞 타일 중앙으로 한 칸 이동 시작
        // </summary>
        public void StartTileMove()
        {
            // 이미 이동 중인 경우 중복 이동 방지
            if (mIsMoving)
            {
                return;
            }

            if (mMoveDirection == Vector2.zero)
            {
                return;
            }

            Vector3Int moveCell = new Vector3Int(Mathf.RoundToInt(mMoveDirection.x), Mathf.RoundToInt(mMoveDirection.y), 0);

            // 현재 플레이어가 위치한 셀 계산
            Vector3Int currentCell  = mGrid.WorldToCell(mRigidbody2D.position);

            // 입력 방향으로 한 칸 앞의 셀 계산
            Vector3Int targetCell   = currentCell + moveCell;

            // 목표 셀에서 이동을 막는 모든 타일 종류 조회
            List<EBlockedTileType> blockedTileTypes = mTilemapManager.GetBlockedTileTypes(targetCell);

            // =========================================
            // 아래로 이동할 때 앞 칸의 장애물이 Hill뿐이면 점프
            // =========================================
            if (mMoveDirection == Vector2.down &&
                blockedTileTypes.Count == 1 && blockedTileTypes[0] == EBlockedTileType.Hill)
            {
                // Hill 타일을 넘어 두 칸 앞에 착지
                Vector3Int landingCell = targetCell + moveCell;

                // 착지할 타일이 없거나 장애물이 있으면 이동 시작 차단
                if (!mTilemapManager.IsWalkable(landingCell))
                {
                    mIsMoving = false;

                    return;
                }

                Vector3 landingCenter = mGrid.GetCellCenterWorld(landingCell);
                Vector2 landingPosition = new Vector2(landingCenter.x, landingCenter.y);

                mMoveVersion++;

                StartCoroutine(JumpToCell(landingPosition, mMoveVersion));

                return;
            }

            // =========================================
            // 기존 일반 이동 불가 검사
            // =========================================
            if (blockedTileTypes.Count > 0)
            {
                mIsMoving = false;

                return;
            }

            // 목표 셀의 정확한 중앙 좌표 조회
            Vector3 targetCellCenter = mGrid.GetCellCenterWorld(targetCell);

            // Vector3 좌표를 Vector2로 변환
            mTargetPosition = new Vector2(targetCellCenter.x, targetCellCenter.y);

            // 새 이동 시작 시 이동 번호 증가
            mMoveVersion++;

            // 점프 후 다시 걸을 때 걷기 애니메이션 재생
            SetMoveAnimation(true);

            // 이번 이동의 번호를 코루틴에 전달
            StartCoroutine(MoveToCell(mTargetPosition, mMoveVersion));
        }

        // <summary>
        // 이동 방향을 Animator에 전달
        // </summary>
        public void SetDirectionAnimation(Vector2 moveDirection)
        {
            if (mAnimator == null)
            {
                return;
            }

            mAnimator.SetFloat("MoveX", moveDirection.x);

            mAnimator.SetFloat("MoveY", moveDirection.y);
        }

        // <summary>
        // 걷기 애니메이션 재생 여부 설정
        // </summary>
        public void SetMoveAnimation(bool isMoving)
        {
            if (mAnimator == null)
            {
                return;
            }

            mAnimator.SetBool("IsMove", isMoving);
        }

        // </summary>
        // Player가 한 칸 이동을 완료했을 때
        // 현재 위치에서 수풀을 밟은 횟수 확인
        // </summary>
        private void CheckEncounter()
        {
            if (RPGGame.Instance == null)
            {
                return;
            }

            if (RPGGame.Instance.EncounterManager == null)
            {
                return;
            }

            // 현재 Player가 위치한 Grid Cell 조회
            Vector3Int currentCell = mGrid.WorldToCell(mRigidbody2D.position);

            // 현재 셀이 수풀인지 확인하고
            // 수풀 위에서 다섯 번째 이동을 마쳤는지 판정
            bool isEncounter = RPGGame.Instance.EncounterManager.TryEncounter(currentCell);

            //인카운터가 발생하지 않았다면
            // 필드 이동 계속
            if (isEncounter != true)
            {
                return;
            }

            Log.Info($"Player : Grass Encounter -"  +
                $"Cell = {currentCell}, " +
                $"Direction = {mMoveDirection}");

            RPGGame.Instance.RequestBattle();
        }

        // <summary>
        // 플레이어를 목표 타일 중앙까지 부드럽게 이동
        // </summary>
        private IEnumerator MoveToCell(Vector2 targetPosition, int moveVersion)
        {
            // 이동이 끝날 때까지 추가 이동 차단
            mIsMoving = true;

            while (Vector2.Distance(mRigidbody2D.position, mTargetPosition) > 0.01f)
            {
                // 워프 등으로 이동 번호가 바뀌었다면
                // 이전 이동 코루틴 즉시 종료
                if (moveVersion != mMoveVersion)
                {
                    yield break;
                }

                Vector2 nextPosition = Vector2.MoveTowards(mRigidbody2D.position, mTargetPosition, mSpeed * Time.fixedDeltaTime);

                mRigidbody2D.MovePosition(nextPosition);

                yield return new WaitForFixedUpdate();
            }

            // 이동 완료 직전에도 기존 이동의 취소 여부 확인
            if (moveVersion != mMoveVersion)
            {
                yield break;
            }

            CompleteTileMove(targetPosition);
        }

        // <summary>
        // 본체는 착지 셀까지 이동하고 캐릭터 그림은 포물선 궤적을 따라 이동
        // </summary>
        private IEnumerator JumpToCell(Vector2 landingPosition, int moveVersion)
        {
            // 착지할 때까지 추가 이동 차단
            mIsMoving = true;

            Vector2 startPosition = mRigidbody2D.position;

            // 물리 갱신 한 주기를 최소 점프 시간으로 설정
            float duration = Mathf.Max(mJumpDuration, Time.fixedDeltaTime);
            float elapsedTime = 0f;
            WaitForFixedUpdate waitForPhysics = new WaitForFixedUpdate();

            // 걷기 애니메이션을 멈추고 아래를 바라보는 대기 자세로 즉시 전환
            SetDirectionAnimation(Vector2.down);
            SetMoveAnimation(false);
            if (mAnimator != null)
            {
                mAnimator.Play("Base Layer.Idle", 0, 0f);
            }

            // 부모의 배율과 관계없이 설정한 높이만큼 올라가도록 로컬 좌표로 변환
            Vector3 localJumpHeight = Vector3.zero;
            if (mVisual != null)
            {
                localJumpHeight = mVisual.parent.InverseTransformVector(Vector3.up * mJumpHeight);
            }

            while (elapsedTime < duration)
            {
                // 진행률에 맞춰 본체를 착지 지점으로 이동한 뒤 물리 갱신 대기
                elapsedTime += Time.fixedDeltaTime;
                float progress = Mathf.Clamp01(elapsedTime / duration);
                mRigidbody2D.MovePosition(Vector2.Lerp(startPosition, landingPosition, progress));
                yield return waitForPhysics;

                if (moveVersion != mMoveVersion)
                {
                    // 이동 취소 시 높이 보정만 되돌리고 착지 처리 생략
                    ResetJumpVisual();
                    yield break;
                }

                if (mVisual != null)
                {
                    // 점프 중간에 최고점에 도달하고 착지 시 기본 높이로 복귀
                    float arc = 4f * progress * (1f - progress);
                    mVisual.localPosition = mVisualRestPosition + localJumpHeight * arc;
                }
            }

            // 캐릭터 그림을 원래 높이로 되돌린 뒤 도착한 셀 처리
            ResetJumpVisual();
            CompleteTileMove(landingPosition);
        }

        // <summary>
        // 점프로 이동한 캐릭터 그림을 저장해 둔 위치로 복원
        // </summary>
        private void ResetJumpVisual()
        {
            if (mVisual != null)
            {
                mVisual.localPosition = mVisualRestPosition;
            }
        }

        // <summary>
        // 걷기 또는 점프가 끝나면 도착한 셀을 한 번만 처리
        // </summary>
        private void CompleteTileMove(Vector2 targetPosition)
        {
            // 배틀 전환 시에도 도착 위치를 저장할 수 있도록 Rigidbody와 Transform을 셀 중앙에 정렬
            mRigidbody2D.position = targetPosition;
            transform.position = new Vector3(targetPosition.x, targetPosition.y, transform.position.z);

            // 현재 타일맵을 갱신한 뒤 도착한 셀에서 수풀 인카운터 확인
            mTilemapManager?.RefreshTilemaps();
            CheckEncounter();
            mIsMoving = false;
        }
    }
}