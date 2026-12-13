using System;
using System.Collections.Generic;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Monster
{
    // <summary>
    // GameFramework에 등록해 기술 명중률, 타입 상성, 피해량 계산
    // </summary>
    public sealed class BattleDamageCalculator : GameFrameworkComponent
    {
        // "공격 타입:방어 타입"을 키로 사용하며 타입 이름의 대소문자 구분 없음
        private static readonly Dictionary<string, float> mTypeChart =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        // 기본 배율인 1배와 다른 조합을 공격 타입별로 등록
        static BattleDamageCalculator()
        {
            // 노말 타입 공격
            Add("Normal", "Rock Steel", 0.5f);
            Add("Normal", "Ghost", 0f);

            // 불꽃, 물, 전기 타입 공격
            Add("Fire", "Grass Ice Bug Steel", 2f);
            Add("Fire", "Fire Water Rock Dragon", 0.5f);

            Add("Water", "Fire Ground Rock", 2f);
            Add("Water", "Water Grass Dragon", 0.5f);

            Add("Electric", "Water Flying", 2f);
            Add("Electric", "Electric Grass Dragon", 0.5f);
            Add("Electric", "Ground", 0f);

            // 풀, 얼음, 격투 타입 공격
            Add("Grass", "Water Ground Rock", 2f);
            Add("Grass", "Fire Grass Poison Flying Bug Dragon Steel", 0.5f);

            Add("Ice", "Grass Ground Flying Dragon", 2f);
            Add("Ice", "Fire Water Ice Steel", 0.5f);

            Add("Fighting", "Normal Ice Rock Dark Steel", 2f);
            Add("Fighting", "Poison Flying Psychic Bug Fairy", 0.5f);
            Add("Fighting", "Ghost", 0f);

            // 독 타입 공격
            Add("Poison", "Grass Fairy", 2f);
            Add("Poison", "Poison Ground Rock Ghost", 0.5f);
            Add("Poison", "Steel", 0f);

            // [추가] 땅 타입 공격
            Add("Ground", "Fire Electric Poison Rock Steel", 2f);
            Add("Ground", "Grass Bug", 0.5f);
            Add("Ground", "Flying", 0f);

            // 비행, 에스퍼 타입 공격
            Add("Flying", "Grass Fighting Bug", 2f);
            Add("Flying", "Electric Rock Steel", 0.5f);

            Add("Psychic", "Fighting Poison", 2f);
            Add("Psychic", "Psychic Steel", 0.5f);
            Add("Psychic", "Dark", 0f);

            // 벌레, 바위, 고스트 타입 공격
            Add("Bug", "Grass Psychic Dark", 2f);
            Add("Bug", "Fire Fighting Poison Flying Ghost Steel Fairy", 0.5f);

            Add("Rock", "Fire Ice Flying Bug", 2f);
            Add("Rock", "Fighting Ground Steel", 0.5f);

            Add("Ghost", "Psychic Ghost", 2f);
            Add("Ghost", "Dark", 0.5f);
            Add("Ghost", "Normal", 0f);

            // 드래곤, 악, 강철, 페어리 타입 공격
            Add("Dragon", "Dragon", 2f);
            Add("Dragon", "Steel", 0.5f);
            Add("Dragon", "Fairy", 0f);

            Add("Dark", "Psychic Ghost", 2f);
            Add("Dark", "Fighting Dark Fairy", 0.5f);

            Add("Steel", "Ice Rock Fairy", 2f);
            Add("Steel", "Fire Water Electric Steel", 0.5f);

            Add("Fairy", "Fighting Dragon Dark", 2f);
            Add("Fairy", "Fire Poison Steel", 0.5f);
        }

        // <summary>
        // 하나의 공격 타입과 여러 방어 타입에 동일한 상성 배율 등록
        // </summary>
        private static void Add(string attackType, string defenseTypes, float multiplier)
        {
            // 공백으로 구분된 방어 타입을 각각 등록
            string[] types = defenseTypes.Split(' ');

            for (int index = 0; index < types.Length; index++)
            {
                mTypeChart[attackType + ":" + types[index]] = multiplier;
            }
        }

        // <summary>
        // 기술 정확도를 0~100으로 제한하고 0~99 난수로 명중 여부 판정
        // </summary>
        public bool IsHit(int accuracy)
        {
            return UnityEngine.Random.Range(0, 100) < Mathf.Clamp(accuracy, 0, 100);
        }

        // <summary>
        // 공격 기술과 방어 포켓몬의 타입을 비교해 최종 상성 배율 계산
        // </summary>
        public float GetTypeMultiplier(string attackType, PokemonData defender)
        {
            // 방어 포켓몬이나 기술 타입 정보가 없으면 기본 배율 사용
            if (defender == null || string.IsNullOrEmpty(attackType) == true)
            {
                return 1f;
            }

            // 첫 번째 방어 타입의 배율 계산
            float multiplier = GetSingleTypeMultiplier(attackType, defender.PrimaryType);

            // 두 번째 방어 타입이 첫 번째와 다르면 두 배율을 곱해 적용
            if (defender.SecondaryType != EPokemonType.None && defender.SecondaryType != defender.PrimaryType)
            {
                multiplier *= GetSingleTypeMultiplier(attackType, defender.SecondaryType);
            }

            return multiplier;
        }

        // 공격 타입과 단일 방어 타입의 상성 조회
        private static float GetSingleTypeMultiplier(string attackType, EPokemonType defenseType)
        {
            // 방어 타입이 없으면 상성 보정 미적용
            if (defenseType == EPokemonType.None)
            {
                return 1f;
            }

            float multiplier;
            string key = attackType + ":" + defenseType;

            if (mTypeChart.TryGetValue(key, out multiplier) == true)
            {
                return multiplier;
            }

            // 테이블에 없는 조합은 기본 배율 1배 적용
            return 1f;
        }

        // <summary>
        // 포켓몬 능력치와 기술 데이터로 피해량 계산 후 상성 배율도 반환
        // </summary>
        public int CalculateDamage(PokemonData attacker, PokemonData defender, PokemonSkillInfo skill, out float typeMultiplier)
        {
            typeMultiplier = GetTypeMultiplier(skill.Type, defender);

            // 기술 위력이 없거나 상대가 해당 기술에 면역이면 피해 없음
            if (skill.Power <= 0 || typeMultiplier <= 0f)
            {
                return 0;
            }

            // 특수 기술은 특수공격과 특수방어, 나머지 기술은 공격과 방어 사용
            bool isSpecial = string.Equals(skill.Category, "Special", StringComparison.OrdinalIgnoreCase);

            float attack;
            float defense;

            if (isSpecial)
            {
                attack  = attacker.SpAttack;
                defense = defender.SpDefense;
            }
            else
            {
                attack  = attacker.Attack;
                defense = defender.Defense;
            }

            // 레벨, 기술 위력, 공격 및 방어 능력치로 기본 피해량 계산
            // 방어 값이 0이어도 나눗셈이 가능하도록 능력치 최솟값을 1로 제한
            float levelFactor   = Mathf.Floor(attacker.Level * 2f / 5f + 2f);
            float baseDamage    = Mathf.Floor(levelFactor * skill.Power * Mathf.Max(1f, attack) / Mathf.Max(1f, defense) / 50f) + 2f;

            // 기술과 공격 포켓몬의 타입 일치 여부 확인
            bool sameType = false;
            
            if (string.Equals(skill.Type, attacker.PrimaryType.ToString(), StringComparison.OrdinalIgnoreCase) == true )
            {
                sameType = true;
            }
            else if (attacker.SecondaryType != EPokemonType.None)
            {
                if (string.Equals(skill.Type, attacker.SecondaryType.ToString(), StringComparison.OrdinalIgnoreCase) == true)
                {
                    sameType = true;
                }
            }
            
            // 타입이 일치하면 자속 보너스 1.5배 적용
            float stab;

            if (sameType)
            {
                stab = 1.5f;
            }
            else
            {
                stab = 1f;
            }

            // 피해량에 85%~100% 난수 보정 적용
            float randomMultiplier = UnityEngine.Random.Range(85, 101) / 100f;

            // 모든 보정 적용 후 소수점 이하를 버리고 최소 피해량 1 보장
            return Mathf.Max(1, Mathf.FloorToInt(baseDamage * stab * typeMultiplier * randomMultiplier));
        }
    }
}
