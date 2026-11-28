using System.Collections.Generic;

namespace Monster
{
    // JSON에 기록된 포켓몬 타입을 정의합니다.
    public enum EPokemonType
    {
        // 타입이 없거나 JSON에서 읽을 수 없는 경우에 사용합니다.
        None = 0,
        Normal,
        Fire,
        Water,
        Electric,
        Grass,
        Ice,
        Fighting,
        Poison,
        Ground,
        Flying,
        Psychic,
        Bug,
        Rock,
        Ghost,
        Dragon,
        Dark,
        Steel,
        Fairy
    }

    // 포켓몬의 기본 정보 및 능력치를 관리합니다.
    public class  PokemonData
    {
        public int PokemonId    { get; private set; }
        public string Name      { get; private set; }
        public int Level        { get; private set; }
        public EPokemonType PrimaryType     { get; private set; }
        public EPokemonType SecondaryType   { get; private set; }
        public int MaxHP        { get; private set; }
        public int CurrentHP    { get; private set; }
        public int Attack       { get; private set; }
        public int Action       { get; private set; }
        public int Defense      { get; private set; }
        public int SpAttack     { get; private set; }
        public int SpDefense    { get; private set; }
        public int Speed        { get; private set; }

        // 현재 포켓몬이 사용할 수 있는 기술을 JSON에 등록된 순서로 보관합니다.
        public IReadOnlyList<PokemonSkillInfo> Skills { get; private set; }

        // JSON에서 읽은 정보로 포켓몬 개체의 전투 데이터를 초기화합니다.
        public PokemonData(PokemonInfo pokemonInfo)
        {
            if (pokemonInfo == null)
            {
                throw new System.ArgumentNullException(nameof(pokemonInfo));
            }

            PokemonId   = pokemonInfo.PokemonId;
            Name        = pokemonInfo.Name;
            Level       = pokemonInfo.Level;

            // 대소문자 구분 없이 타입을 읽고, 변환할 수 없는 경우 None을 사용합니다.
            EPokemonType primaryType;
            EPokemonType secondaryType;

            if (System.Enum.TryParse(pokemonInfo.PrimaryType, true, out primaryType) == true)
            {
                PrimaryType = primaryType;
            }
            else
            {
                PrimaryType = EPokemonType.None;
            }

            if (System.Enum.TryParse(pokemonInfo.SecondaryType, true, out secondaryType) == true)
            {
                SecondaryType = secondaryType;
            }
            else
            {
                SecondaryType = EPokemonType.None;
            }

            // 최대 체력은 0 이상이며, 현재 체력은 최대 체력 범위로 제한합니다.
            MaxHP       = System.Math.Max(0, pokemonInfo.MaxHP);
            CurrentHP   = System.Math.Clamp(pokemonInfo.CurrentHP, 0, MaxHP);

            Attack      = pokemonInfo.Attack;
            Action      = pokemonInfo.Action;
            Defense     = pokemonInfo.Defense;
            SpAttack    = pokemonInfo.SpAttack;
            SpDefense   = pokemonInfo.SpDefense;
            Speed       = pokemonInfo.Speed;

            if (pokemonInfo.Skills != null)
            {
                Skills = pokemonInfo.Skills;
            }
            else
            {
                Skills = System.Array.Empty<PokemonSkillInfo>();
            }

            // 전투 중 PP가 바뀌어도 원본 데이터와 다른 개체에 영향을 주지 않도록 기술을 복사합니다.
            PokemonSkillInfo[] originalSkills;

            if (pokemonInfo.Skills == null)
            {
                originalSkills = System.Array.Empty<PokemonSkillInfo>();
            }
            else
            {
                originalSkills = pokemonInfo.Skills;
            }

            PokemonSkillInfo[] ownedSkills = new PokemonSkillInfo[originalSkills.Length];

            for (int index = 0; index < originalSkills.Length; index++)
            {
                PokemonSkillInfo skill = originalSkills[index];

                if (skill == null)
                {
                    // 메뉴에서 기술 순서가 밀리지 않도록 빈 슬롯을 유지합니다.
                    continue;
                }

                ownedSkills[index] = new PokemonSkillInfo
                {
                    Name        = skill.Name,
                    Type        = skill.Type,
                    Category    = skill.Category,
                    Power       = skill.Power,
                    Accuracy    = skill.Accuracy,
                    MaxPP       = skill.MaxPP,
                    CurrentPP   = skill.CurrentPP,
                    Priority    = skill.Priority
                };
            }

            Skills = ownedSkills;
        }

        // 받은 체력 값을 0에서 최대 체력 사이로 제한해 저장합니다.
        public void SetHP(int hp)
        {
            CurrentHP = System.Math.Clamp(hp, 0, MaxHP);
        }
    }
}