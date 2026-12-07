using System;
using DungeonMaster.Core.Random;
using DungeonMaster.Core.Stats;

namespace DungeonMaster.Game.Characters
{
    public sealed class CharacterFactory
    {
        public const int DefaultBossLevel = 3;
        public const string BossName = "Повелитель подземелья";

        private static readonly string[][] HeroNames =
        {
            new[] { "Грок", "Урзул", "Бранка", "Торгрим", "Рагна" },
            new[] { "Алдрик", "Брианна", "Гаррет", "Сигурд", "Мирена" },
            new[] { "Элиндор", "Мерлин", "Исольда", "Зариэль", "Орион" },
            new[] { "Тень", "Ласка", "Кираэль", "Вексель", "Нира" },
        };

        private readonly IRandom random;
        private int nextId = 1;

        public CharacterFactory(IRandom random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public Hero CreateHero(CharacterClass cls, int level)
        {
            ValidateLevel(level);
            var definition = ClassCatalog.Get(cls);
            var attack = definition.AttackAbility;
            var abilities = GenerateHeroAbilities(cls, ref attack);
            var name = random.Pick(HeroNames[(int)cls]);
            var hero = new Hero(nextId++, name, definition, abilities, attack, 1);
            RaiseTo(hero, level);
            return hero;
        }

        public Hero CreateRandomHero(int level)
        {
            return CreateHero(random.Pick(ClassCatalog.All).Class, level);
        }

        public Boss CreateBoss(CharacterClass cls, int level = DefaultBossLevel)
        {
            ValidateLevel(level);
            var definition = ClassCatalog.Get(cls);
            var abilities = GenerateBossAbilities(cls);
            var boss = new Boss(nextId++, BossName, definition, abilities, definition.AttackAbility, 1);
            RaiseTo(boss, level);
            return boss;
        }

        public Boss CreateRandomBoss(int level = DefaultBossLevel)
        {
            return CreateBoss(random.Pick(ClassCatalog.All).Class, level);
        }

        private static void ValidateLevel(int level)
        {
            if (level < AbilityMath.MinLevel || level > AbilityMath.MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Level must be between 1 and 20.");
            }
        }

        private static void RaiseTo(Character character, int level)
        {
            while (character.Level < level)
            {
                character.LevelUp();
            }
        }

        private int Roll(int min, int max) => random.Range(min, max);

        private int Free() => random.Range(8, 12);

        private AbilityScores GenerateHeroAbilities(CharacterClass cls, ref Ability attack)
        {
            switch (cls)
            {
                case CharacterClass.Barbarian:
                    return new AbilityScores(
                        Roll(16, 17), Roll(12, 14), Roll(15, 17), Roll(8, 10), Free(), Roll(8, 10));
                case CharacterClass.Fighter:
                    int str;
                    int dex;
                    if (random.Chance(0.5))
                    {
                        attack = Ability.Dexterity;
                        dex = Roll(16, 17);
                        str = Free();
                    }
                    else
                    {
                        str = Roll(16, 17);
                        dex = Free();
                    }

                    return new AbilityScores(str, dex, Roll(14, 16), Roll(8, 10), Roll(10, 12), Roll(8, 10));
                case CharacterClass.Wizard:
                    return new AbilityScores(
                        Roll(8, 10), Roll(14, 16), Roll(13, 15), Roll(16, 17), Free(), Roll(8, 10));
                case CharacterClass.Rogue:
                    return new AbilityScores(
                        Roll(8, 10), Roll(16, 17), Roll(13, 14), Roll(12, 14), Roll(12, 14), Roll(12, 14));
                default:
                    throw new ArgumentOutOfRangeException(nameof(cls), cls, "Unknown class.");
            }
        }

        private AbilityScores GenerateBossAbilities(CharacterClass cls)
        {
            switch (cls)
            {
                case CharacterClass.Fighter:
                    return new AbilityScores(16, 12, 16, Free(), Free(), Free());
                case CharacterClass.Barbarian:
                    return new AbilityScores(16, 14, 16, Roll(8, 10), Roll(8, 10), Roll(8, 10));
                case CharacterClass.Rogue:
                    return new AbilityScores(Roll(8, 10), 16, 14, Roll(8, 10), 14, 14);
                case CharacterClass.Wizard:
                    return new AbilityScores(Free(), 14, 14, 16, Free(), Free());
                default:
                    throw new ArgumentOutOfRangeException(nameof(cls), cls, "Unknown class.");
            }
        }
    }
}
