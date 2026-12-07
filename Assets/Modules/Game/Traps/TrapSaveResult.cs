namespace DungeonMaster.Game.Traps
{
    /// <summary>Результат спасброска против ловушки. Урон здесь не применяется, только вычислен.</summary>
    public sealed class TrapSaveResult
    {
        public TrapSaveResult(TrapType trap, int naturalRoll, int saveTotal, int saveDc, bool saved, int damage)
        {
            Trap = trap;
            NaturalRoll = naturalRoll;
            SaveTotal = saveTotal;
            SaveDc = saveDc;
            Saved = saved;
            Damage = damage;
        }

        public TrapType Trap { get; }

        public int NaturalRoll { get; }

        public int SaveTotal { get; }

        public int SaveDc { get; }

        public bool Saved { get; }

        /// <summary>Урон при провале спасброска; 0 при успехе.</summary>
        public int Damage { get; }
    }
}
