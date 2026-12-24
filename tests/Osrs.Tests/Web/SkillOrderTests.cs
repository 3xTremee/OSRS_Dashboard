using Osrs.Web.Data;
using Osrs.Web.Features.Skills;

namespace Osrs.Tests.Web;

public class SkillOrderTests
{
    private static readonly SkillEntry[] Skills =
    [
        new() { Name = "Overall", Level = 200, Xp = 26_000_000 }, new() { Name = "Newskill", Level = 1 },
        new() { Name = "Mining", Level = 89, Xp = 4_897_221 }, new() { Name = "Hitpoints", Level = 99, Xp = 32_000_000 },
        new() { Name = "Attack", Level = 99, Xp = 13_862_543 }, new() { Name = "Agility", Level = 78, Xp = 1_667_039 }
    ];

    [Fact]
    public void In_game_order_puts_unknown_skills_last() =>
        Assert.Equal(["Attack", "Hitpoints", "Mining", "Agility", "Newskill"], SkillOrder.AsInGame(Skills).Select(s => s.Name));

    [Fact]
    public void Closest_to_99_puts_finished_skills_last() =>
        Assert.Equal(["Mining", "Agility", "Newskill"], SkillOrder.ClosestTo99(Skills).Take(3).Select(s => s.Name));
}
