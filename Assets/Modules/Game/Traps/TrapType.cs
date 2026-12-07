namespace DungeonMaster.Game.Traps
{
    /// <summary>Типы ловушек из диздока.</summary>
    public enum TrapType
    {
        ArrowPressurePlate = 0, // Нажимная плита со стрелами
        PitTrapdoor = 1,        // Поворотный люк в яму
        SwingingPendulum = 2,   // Качающийся маятник
        RottenSpikedFloor = 3,  // Гнилой пол с шипами
        CeilingNet = 4,         // Сеть под потолком
        GasCylinder = 5,        // Газовый баллон
        FloorRune = 6,          // Руна на полу
        FragileSlab = 7,        // Хрупкая плита
    }
}
