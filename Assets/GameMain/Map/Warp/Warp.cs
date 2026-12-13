using TMPro;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Monster
{
    public class Warp : EntityLogic
    {
        public void WarpPlayer(Player player)
        {
            // 매개변수로 전달받은 player 검사
            if (player == null)
            {
                Debug.LogWarning("Player를 찾을 수 없습니다.");

                return;
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            // 실제 워프 포인트에 들어온 Player 조회
            Player pㅣayer = collision.GetComponent<Player>();

            if (pㅣayer == null)
            {
                return;
            }

            // 위에서 찾은 Player를 WarpPlayer 함수에 전달
            WarpPlayer(pㅣayer);
        }
    }
}