using UnityEngine;

namespace Monster
{

    // <summary>
    // TargetTableObject를 상속받는 Entity들이
    // 공통으로 사용하는 데이터 클래스
    // </summary>
    public class TargetTableObjectData
    {
        // <summary> 
        // Entity의 고유 ID
        // </summary>
        public int Id
        {
            get;
            private set;
        }
        
        // <summary>
        // Entity 종류를 구분하는 타입 ID
        // </summary>
        public int TypeId
        {
            get;
            private set;
        }

        // <summary>
        // Entity 생성 시 초기 상태
        public EObjectState InitialState
        {
            get;
            private set;
        }

        protected TargetTableObjectData(int id, int typeId, EObjectState initialState)
        {
            Id = id;
            TypeId = typeId;

            InitialState = initialState;
        }
    }
}