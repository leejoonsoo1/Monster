using UnityEngine;

namespace Monster
{
    // <summary>
    // Player의 대기 상태
    // 방향키 입력을 기다리다가 입력이 들어오면 Move 상태로 전환
    // </summary>
    public class PlayerIdleState : PlayerState
    {
        public PlayerIdleState(Player player) : base(player)
        {

        }

        public override void Enter()
        {
            // Idle 상태 진입 시 걷기 애니메이션 종료
            mPlayer.SetMoveAnimation(false);
        }

        public override void Update()
        {
            {
                // 방향키 입력 확인
                Vector2 moveDirection = mPlayer.GetMoveDirection();

                // 입력이 없으면 Idle 상태 유지
                if (moveDirection == Vector2.zero)
                {
                    return;
                }

                // 캐릭터가 바라보는 방향 변경
                mPlayer.SetDirectionAnimation(moveDirection);

                // 이동 방향 저장
                mPlayer.mMoveDirection = moveDirection;

                // Move 상태로 전환
                mPlayer.ChangeState(mPlayer.MoveState);
            }
        }
    }
}