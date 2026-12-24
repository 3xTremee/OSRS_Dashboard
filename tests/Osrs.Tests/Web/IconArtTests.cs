using System.Xml.Linq;
using Osrs.Core.Drops;
using Osrs.Web.Components.Shared;
using Osrs.Web.Features.Skills;
using Osrs.Web.Features.Tracking;

namespace Osrs.Tests.Web;

public class IconArtTests
{
    [Fact]
    public void Everything_you_can_pick_has_an_icon()
    {
        var keys = Catalogue.All.Select(c => c.Slug)
            .Concat(Catalogue.All.SelectMany(c => c.LogItems).Select(i => i.Key))
            .Concat(Catalogue.All.SelectMany(c => c.Tables).SelectMany(t => t.Goals).Where(g => g.LogItems.Count == 1).Select(g => g.Key))
            .Concat(Catalogue.MegaRares.Select(m => m.Key))
            .Concat(SkillOrder.Names);
        Assert.All(keys.Distinct(), key => Assert.True(IconArt.Has(key), $"No icon for {key}"));
    }

    [Fact]
    public void Every_icon_is_valid_and_uses_only_shapes()
    {
        string[] shapes = ["path", "circle", "ellipse"];
        foreach (var art in IconArt.All.Append(IconArt.Unknown))
            Assert.All(XElement.Parse($"<svg>{art.Svg}</svg>").Elements(), e => Assert.Contains(e.Name.LocalName, shapes));
    }

    [Fact]
    public void An_unknown_key_gets_the_question_mark()
    {
        Assert.Same(IconArt.Unknown, IconArt.For("a-new-item"));
        Assert.Same(IconArt.Unknown, IconArt.For(null));
    }

    [Theory]
    [InlineData(1_000L, 100L, 10)]
    [InlineData(1_001L, 100L, 11)]
    [InlineData(1_000L, 0L, null)]
    [InlineData(null, 100L, null)]
    public void Raids_that_pay_for_a_mega_rare(long? price, long perRaid, int? expected) =>
        Assert.Equal(expected, new MegaRareView(Catalogue.MegaRares[0], 0, 0, false, 0, price).RaidsFor(perRaid));
}
