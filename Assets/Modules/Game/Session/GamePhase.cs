namespace DungeonMaster.Game.Session
{
    public enum GamePhase
    {
        /// <summary>Игрок размещает карточки и нажимает «Готов».</summary>
        Building,

        /// <summary>Герои победили босса — игра окончена.</summary>
        GameOver,
    }
}
