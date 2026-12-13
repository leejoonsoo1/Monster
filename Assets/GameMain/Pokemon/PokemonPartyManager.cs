using System.Collections.Generic;

namespace Monster
{
    public class PokemonPartyManager
    {
        // 소지 가능한 최대 포켓몬 수
        public const int MaxPartyCount = 6;

        // 현재 소지 중인 포켓몬 목록
        private List<PokemonData> mPokemonParty = new List<PokemonData>();

        // 현재 소지한 포켓몬 수
        public int Count { get { return mPokemonParty.Count; } }
        
        // 소지 포켓몬 목록에 포켓몬 추가
        public bool AddPokemon(PokemonData pokemonData)
        {
            if (pokemonData == null)
            {
                return false;
            }

            // 이미 6마리를 소지한 경우 추가 불가
            if (mPokemonParty.Count >= MaxPartyCount)
            {
                return false;
            }

            mPokemonParty.Add(pokemonData);

            return true;
        }

        // 지정한 위치의 포켓몬 조회
        public PokemonData GetPokemon(int index)
        {
            if (index < 0 || index >= mPokemonParty.Count)
            {
                return null;
            }

            return mPokemonParty[index];
        }

        // 지정한 위치의 포켓몬 제거
        public bool RemovePokemon(int index)
        {
            if (index < 0 || index >= mPokemonParty.Count)
            {
                return false;
            }

            mPokemonParty.RemoveAt(index);

            return true;
        }
    }
}