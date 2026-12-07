using DungeonMaster.Game.Dungeon;

namespace DungeonMaster.Game.Session
{
    public enum CommandError
    {
        None,
        WrongPhase,
        CardNotFound,
        WrongCardKind,
        Placement,
    }

    /// <summary>Результат команды игрока.</summary>
    public readonly struct CommandResult
    {
        private CommandResult(CommandError error, PlacementError placementError)
        {
            Error = error;
            PlacementError = placementError;
        }

        public CommandError Error { get; }

        /// <summary>Причина отказа размещения, если <see cref="Error"/> == <see cref="CommandError.Placement"/>.</summary>
        public PlacementError PlacementError { get; }

        public bool Success => Error == CommandError.None;

        public static CommandResult Ok => new CommandResult(CommandError.None, PlacementError.None);

        public static CommandResult Fail(CommandError error) => new CommandResult(error, PlacementError.None);

        public static CommandResult FromPlacement(PlacementError error)
        {
            return error == PlacementError.None
                ? Ok
                : new CommandResult(CommandError.Placement, error);
        }

        public override string ToString() => Error == CommandError.Placement ? $"{Error}:{PlacementError}" : Error.ToString();
    }
}
