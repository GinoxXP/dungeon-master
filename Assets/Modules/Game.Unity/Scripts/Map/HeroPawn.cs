using DungeonMaster.Core.Hex;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>
    /// Пешка героя на доске во время проигрывания хода. Слот — место героя в отряде:
    /// по нему выбирается цвет пешки (и карточки героя) и смещение пешки на гексе.
    /// </summary>
    public sealed class HeroPawn
    {
        public HeroPawn(int heroId, int slot, HexCoord coord)
        {
            HeroId = heroId;
            Slot = slot;
            Coord = coord;
        }

        public int HeroId { get; }

        public int Slot { get; }

        /// <summary>Гекс, на котором стоит (или лежит) пешка.</summary>
        public HexCoord Coord { get; internal set; }

        /// <summary>Герой погиб: пешка упала и остаётся на гексе гибели.</summary>
        public bool IsDead { get; internal set; }
    }
}
