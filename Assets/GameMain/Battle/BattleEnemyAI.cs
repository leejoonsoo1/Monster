using System.Collections.Generic;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Monster
{
    // 상대 포켓몬이 자신의 턴에 사용할 공격 기술을 고르고 피해를 적용합니다.
    public sealed class BattleEnemyAI : GameFrameworkComponent
    {
        // PP가 남아 있는 공격 기술 중 하나를 무작위로 선택합니다.
        public PokemonSkillInfo SelectSkill(PokemonData attacker)
        {
            if (attacker == null || attacker.CurrentHP <= 0 || attacker.Skills == null)
            {
                return null;
            }

            List<PokemonSkillInfo> availableSkills = new List<PokemonSkillInfo>();

            foreach(PokemonSkillInfo skill in attacker.Skills)
            {
                if (skill != null && skill.Power > 0 && skill.CurrentPP > 0)
                {
                    availableSkills.Add(skill);
                }
            }

            if (availableSkills.Count == 0)
            {
                return null;
            }

            int selectedIndex = Random.Range(0, availableSkills.Count);

            return availableSkills[selectedIndex];
        }
    }
}