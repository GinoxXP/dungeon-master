namespace DungeonMaster.Game.Cards
{
    public abstract class Card
    {
        protected Card(int id)
        {
            Id = id;
        }

        public int Id { get; }

        public abstract CardKind Kind { get; }
    }
}
