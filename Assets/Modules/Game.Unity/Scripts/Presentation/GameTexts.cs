using DungeonMaster.Core.Stats;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Events;
using DungeonMaster.Game.Rules;
using DungeonMaster.Game.Session;
using DungeonMaster.Game.Traps;

namespace DungeonMaster.Game.Unity.Presentation
{
    /// <summary>Тексты интерфейса и описания событий журнала.</summary>
    public static class GameTexts
    {
        public static string AbilityShort(Ability ability)
        {
            switch (ability)
            {
                case Ability.Strength: return "СИЛ";
                case Ability.Dexterity: return "ЛОВ";
                case Ability.Constitution: return "ТЕЛ";
                case Ability.Intelligence: return "ИНТ";
                case Ability.Wisdom: return "МДР";
                default: return "ХАР";
            }
        }

        public static string AbilityName(Ability ability)
        {
            switch (ability)
            {
                case Ability.Strength: return "Сила";
                case Ability.Dexterity: return "Ловкость";
                case Ability.Constitution: return "Телосложение";
                case Ability.Intelligence: return "Интеллект";
                case Ability.Wisdom: return "Мудрость";
                default: return "Харизма";
            }
        }

        public static string Signed(int value) => value >= 0 ? "+" + value : value.ToString();

        /// <summary>Урон и спасбросок ловушки против героев уровня <paramref name="heroLevel"/>.</summary>
        public static string TrapSummary(TrapDefinition trap, BalanceSettings balance, int heroLevel)
        {
            var damage = TrapResolver.EffectiveDamage(trap, balance, heroLevel);
            var dc = TrapResolver.EffectiveDc(trap, balance, heroLevel);
            return $"{damage} · {AbilityShort(trap.SaveAbility)} {dc}";
        }

        public static string Round(int round, int bossLevel) => $"Раунд {round} · Босс ур. {bossLevel}";

        public static string Command(CommandResult result)
        {
            switch (result.Error)
            {
                case CommandError.None: return string.Empty;
                case CommandError.WrongPhase: return "Игра окончена";
                case CommandError.CardNotFound: return "Выберите карточку";
                case CommandError.WrongCardKind: return "Эта карточка сюда не подходит";
            }

            switch (result.PlacementError)
            {
                case PlacementError.Occupied: return "Клетка занята";
                case PlacementError.NotConnected: return "Проход должен продолжать путь от логова";
                case PlacementError.NoExits: return "У прохода нет выходов";
                case PlacementError.CellNotFound: return "Ловушку можно поставить только на проход";
                case PlacementError.IsLair: return "Нельзя ставить ловушку в логово";
                case PlacementError.TrapAlreadyPresent: return "Здесь уже есть ловушка";
                default: return result.ToString();
            }
        }

        public static string Describe(IGameEvent gameEvent)
        {
            switch (gameEvent)
            {
                case RoundStarted e: return $"Раунд {e.Round}: к подземелью идут {e.Party.Members.Count} героя(ев)";
                case PartySpawned _: return "Отряд героев вошёл в подземелье";
                case PartyMoved _: return null;
                case TrapTriggered e:
                    var trap = TrapCatalog.Get(e.Trap).DisplayName;
                    if (!e.Result.Saved)
                    {
                        return $"{trap}: {e.Hero.Name} получает {e.Result.Damage} урона";
                    }

                    return e.Result.Damage > 0
                        ? $"{trap}: {e.Hero.Name} частично увернулся, {e.Result.Damage} урона"
                        : $"{trap}: {e.Hero.Name} увернулся ({e.Result.SaveTotal} против {e.Result.SaveDc})";
                case TrapSpent e: return $"{TrapCatalog.Get(e.Trap).DisplayName} разрядилась";
                case CharacterDied e: return $"{e.Character.Name} погибает";
                case BattleStarted _: return "Герои добрались до логова — бой!";
                case AttackResolved e:
                    return e.Result.Hit
                        ? $"{e.Result.Attacker.Name} бьёт {e.Result.Target.Name}: {e.Result.Damage} урона"
                        : $"{e.Result.Attacker.Name} промахивается по {e.Result.Target.Name}";
                case BattleEnded e: return e.BossWon ? "Босс отбился!" : "Босс повержен…";
                case RoundEnded e: return Outcome(e.Outcome);
                case BossLeveledUp e: return $"Босс достиг {e.NewLevel} уровня";
                case GameOver e: return $"Герои забрали золото. Отбито раундов: {e.RoundsSurvived}";
                default: return null;
            }
        }

        public static string Outcome(RoundOutcome outcome)
        {
            switch (outcome)
            {
                case RoundOutcome.HeroesDiedInDungeon: return "Все герои погибли в ловушках";
                case RoundOutcome.HeroesGotLost: return "Герои заблудились и ушли";
                case RoundOutcome.BossWonBattle: return "Раунд отбит";
                default: return "Герои победили босса";
            }
        }

        public static string ClassName(CharacterClass characterClass) => ClassCatalog.Get(characterClass).DisplayName;
    }
}
