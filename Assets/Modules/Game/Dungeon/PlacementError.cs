namespace DungeonMaster.Game.Dungeon
{
    /// <summary>Результат проверки/выполнения размещения прохода или ловушки.</summary>
    public enum PlacementError
    {
        None = 0,
        Occupied,
        NotConnected,
        NoExits,
        CellNotFound,
        IsLair,
        TrapAlreadyPresent,
    }
}
