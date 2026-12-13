namespace Monster
{
    // <summary>
    // Player의 모든 상태가 상속받는 기본 State 클래스
    // </summary>
    public abstract class PlayerState
    {
        protected Player mPlayer;
        protected PlayerState(Player player)
        {
            mPlayer = player;
        }

        // <summary>
        // 해당 상태 진입 시 한 번 호출
        // </summary>
        public virtual void Enter()
        {

        }

        // <summary>
        // 해당 상태에 머무르는 동안 매 프레임 호출
        // </summary>
        public virtual void Update()
        {

        }

        // <summary>
        // 해당 상태를 벗어날 때 한 번 호출
        // </summary>
        public virtual void Exit()
        {

        }
    }
}