using UnityEngine;
namespace Monster
{
    // <summary>
    // Player가 한 타일을 이동하는 상태
    // </summary>
    public class PlayerMoveState : PlayerState
    {
        public PlayerMoveState(Player player) : base (player)
        { 
        }

        public override void Enter()
        {
            // Move 상태 진입 시 걷기 애니메이션 시작
            mPlayer.SetMoveAnimation(true);

            // 한 칸 이동 시작
            mPlayer.StartTileMove();
        }

        public override void Update()
        {
            // 타일 중앙까지 이동 중이면 Move 상태 유지
            if (mPlayer.IsMoving)
            {
                return;
            }

            // 한 칸 이동이 끝났을 때
            // 키를 계속 누르고 있는지 확인
            Vector2 moveDirection = mPlayer.GetMoveDirection();

            // 키를 뗐을 때만 Idle로 복귀
            if (moveDirection == Vector2.zero)
            {
                mPlayer.ChangeState(mPlayer.IdleState);

                return;
            }

            // 키를 계속 누르고 있으면 MoveState 유지
            mPlayer.mMoveDirection = moveDirection;

            // 방향이 바뀌었을 수 있으므로 현재 방향으로 갱신
            mPlayer.SetDirectionAnimation(moveDirection);

            // 다음 한 칸 이동을 즉시 시작
            mPlayer.StartTileMove();
        }

        public override void Exit()
        {
            // Move 상태 종료 시 걷기 애니메이션 종료
            mPlayer.SetMoveAnimation(false);
        }
    }
}