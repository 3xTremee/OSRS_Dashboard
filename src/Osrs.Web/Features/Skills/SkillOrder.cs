using Osrs.Core.Skills;
using Osrs.Web.Data;

namespace Osrs.Web.Features.Skills;

public static class SkillOrder
{
    public const string Total = "Overall";

    /// <summary>The order of the skills tab in the game, read row by row with three skills in each.</summary>
    private static readonly string[] InGame =
    [
        "Attack", "Hitpoints", "Mining",
        "Strength", "Agility", "Smithing",
        "Defence", "Herblore", "Fishing",
        "Ranged", "Thieving", "Cooking",
        "Prayer", "Crafting", "Firemaking",
        "Magic", "Fletching", "Woodcutting",
        "Runecraft", "Slayer", "Farming",
        "Construction", "Hunter", "Sailing"
    ];

    public static IReadOnlyList<string> Names => InGame;

    /// <summary>A skill the site doesn't know yet comes last.</summary>
    public static IReadOnlyList<SkillEntry> AsInGame(IEnumerable<SkillEntry> skills) =>
        [.. Only(skills).OrderBy(s => Array.IndexOf(InGame, s.Name) is >= 0 and var i ? i : InGame.Length)];

    /// <summary>The skill with the least XP left to 99 first, and finished skills last.</summary>
    public static IReadOnlyList<SkillEntry> ClosestTo99(IEnumerable<SkillEntry> skills) =>
        [.. Only(skills).OrderBy(s => Experience.LeftToMax(s.Xp) == 0).ThenBy(s => Experience.LeftToMax(s.Xp))];

    public static IEnumerable<SkillEntry> Only(IEnumerable<SkillEntry> skills) => skills.Where(s => s.Name != Total);
}
