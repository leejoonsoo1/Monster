using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace Monster
{
    public class PlayerRuntimeData
    {
        // 필드 정보 저장 여부
        public bool mHasSavedFieldState { get; private set; }
        
        // Player가 마지막으로 있던 Grid Cell
        public Vector3Int mCellPosition { get; private set; }

        // Player가 마지막으로 바라보던 방향
        public Vector2 mDirection { get; private set; }

        public PlayerRuntimeData()
        {
            mHasSavedFieldState = false;
            mCellPosition = Vector3Int.zero;
            mDirection = Vector2.down;
        }

        // <summary>
        // Battle Scene 전환 전 Player의 현재 필드 상태 저장
        // </summary>
        public void SaveFieldState(Vector3Int cellPosition, Vector2 direction)
        {
            mCellPosition = cellPosition;

            if (direction != Vector2.zero)
            {
                mDirection = direction;
            }

            mHasSavedFieldState = true;
        }

        // <summary>
        // 저장된 필드 정보 초기화
        // </summary>
        public void Clear()
        {
            mHasSavedFieldState = false;
            mCellPosition = Vector3Int.zero;
            mDirection = Vector2.down;
        }
    }
}