using System.Collections.Generic;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Monster
{
    // 상대 포켓몬의 턴에 사용할 공격 기술 선택 및 피해 적용
    public sealed class BattleEnemyAI : GameFrameworkComponent
    {
        // PP가 남은 공격 기술 중 하나를 무작위로 선택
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