namespace Osrs.Web.Components.Shared;

/// <summary>
/// Original icons for every drop, skill and boss, drawn for this site on a 64 x 64 canvas. Jagex doesn't allow its game art
/// in companion apps (Fan Content Policy, 6.1.3), so don't replace them with pictures from the game or the OSRS Wiki.
/// </summary>
/// <param name="Color">Used when the icon is shown in color.</param>
/// <param name="Svg">Lines by default. Class "s" is a solid shape and "t" a light tint inside lines.</param>
public sealed record IconArt(string Color, string Svg)
{
    private const string Gold = "#f2c14e", Purple = "#b79cff", Red = "#f07f7f", Green = "#7fd18b", Blue = "#7fb5f5",
        Teal = "#6fd3cd", Orange = "#f3a35c", Pink = "#ee9ac8", Silver = "#c9cfdc", Brown = "#cfa07a";

    public static IconArt Unknown { get; } = new(Silver,
        """<circle class="t" cx="32" cy="32" r="25"/><path d="M24 25C24 14 41 14 41 25C41 32 32 31 32 39"/><circle class="s" cx="32" cy="47" r="2.5"/>""");

    public static IconArt For(string? key) => key is not null && ByKey.TryGetValue(key, out var art) ? art : Unknown;

    public static bool Has(string key) => ByKey.ContainsKey(key);

    public static IReadOnlyCollection<IconArt> All => ByKey.Values;

    private static IconArt Orb(string color, string inside) => new(color,
        $"""<circle class="t" cx="32" cy="32" r="24"/><path d="M16 24C18 18 22 15 27 13"/>{inside}""");

    private static IconArt Vestige(string color, string inside) => new(color,
        $"""<path class="t" d="M32 5L51 19L46 46L32 59L18 46L13 19Z"/><path d="M13 19L32 24L51 19"/>{inside}""");

    private static readonly IconArt GoldRing = new(Gold,
        """<circle cx="32" cy="38" r="20"/><circle cx="32" cy="38" r="13"/><path class="t" d="M24 10H40L44 16L32 25L20 16Z"/>""");

    // Keys: drops use their catalogue key, bosses their slug and skills their name on the hiscores.
    private static readonly Dictionary<string, IconArt> ByKey = new()
    {
        // Mega rares
        ["twisted-bow"] = new(Green, """<path stroke-width="5" d="M14 6C42 8 56 22 58 50"/><path stroke-width="2" d="M14 6L58 50"/><path d="M10 54L52 12M10 54L9 46M10 54L18 55M16 48L15 40M16 48L24 49"/><path class="s" d="M59 5L56 19L45 8Z"/>"""),
        ["scythe-of-vitur"] = new(Red, """<path stroke-width="4" d="M20 60L44 8"/><path class="s" d="M46 5C30-1 11 6 4 27C15 15 28 14 42 17Z"/><path d="M26 34l8 4M21 45l8 4"/>"""),
        ["tumekens-shadow"] = new(Gold, """<path stroke-width="4" d="M12 61L39 26"/><circle class="s" cx="46" cy="17" r="7"/><path d="M36 27C26 15 35 3 49 3M38 29C52 34 63 25 60 11"/><path d="M18 45l8 6M46 10V5M53 17H58"/>"""),
        ["obligator"] = new(Purple, """<path stroke-width="5" d="M7 58L25 36"/><path d="M12 45l8 7"/><ellipse cx="29" cy="31" rx="3" ry="5" transform="rotate(40 29 31)"/><ellipse cx="35" cy="24" rx="3" ry="5" transform="rotate(40 35 24)"/><circle class="s" cx="46" cy="15" r="8.5"/><path d="M46 2v4M46 24v5M32 15h4M56 15h5M56 5l-3 3M56 25l-3-3M36 5l3 3"/>"""),

        // The Fractured Archive
        ["ascension-crossbows"] = new(Gold, """<path stroke-width="4" d="M12 58L44 18M52 58L20 18"/><path d="M28 12C36 6 52 14 54 28M36 12C28 6 12 14 10 28"/><path stroke-width="2" d="M28 12L40 23L54 28M36 12L24 23L10 28"/><path class="s" d="M44 18l8-10 3 3ZM20 18L12 8 9 11Z"/>"""),
        ["horn-of-bran"] = new(Brown, """<path class="t" d="M6 14C10 44 30 57 58 49L54 30C38 38 22 32 16 10Z"/><path d="M22 34l-7 8M38 36l-3 15"/><path class="s" d="M54 28l5 22 3-1-4-22Z"/>"""),
        ["zoryas-tome"] = new(Blue, """<path class="t" d="M12 8h36a4 4 0 0 1 4 4v44H16a4 4 0 0 1-4-4Z"/><path d="M12 50a4 4 0 0 1 4-4h36"/><path class="s" d="M32 13l3.5 9.5L45 26l-9.5 3.5L32 39l-3.5-9.5L19 26l9.5-3.5Z"/>"""),
        ["rondache"] = new(Teal, """<circle class="t" cx="32" cy="32" r="26"/><circle cx="32" cy="32" r="17"/><circle class="s" cx="32" cy="32" r="6"/><path d="M32 6v9M32 49v9M6 32h9M49 32h9"/>"""),
        ["orion"] = new(Purple, """<path stroke-width="2" d="M16 8L25 28L18 54M48 12L38 26L46 56M25 28L32 27L38 26M16 8L48 12"/><path class="s" d="M16 3l1.5 3.5L21 8l-3.5 1.5L16 13l-1.5-3.5L11 8l3.5-1.5ZM46 50l1.7 4.3L52 56l-4.3 1.7L46 62l-1.7-4.3L40 56l4.3-1.7Z"/><circle class="s" cx="48" cy="12" r="3"/><circle class="s" cx="25" cy="28" r="3"/><circle class="s" cx="32" cy="27" r="3"/><circle class="s" cx="38" cy="26" r="3"/><circle class="s" cx="18" cy="54" r="3"/>"""),
        ["fractured-archive"] = new(Purple, """<path class="t" d="M6 24L32 6L58 24Z"/><path d="M6 24H58M12 24V50M23 24V50M41 24V50M52 24V50M6 57H58M8 50H56"/><path d="M34 6L29 15L35 21L30 30L35 38L31 50"/>"""),

        // Phosani's Nightmare
        ["inquisitors-great-helm"] = new(Silver, """<path class="t" d="M14 16C20 6 44 6 50 16V42C46 53 38 58 32 58C26 58 18 53 14 42Z"/><path stroke-width="4" d="M20 28H44"/><path d="M32 28V50M24 40v5M40 40v5M32 8V3"/>"""),
        ["inquisitors-hauberk"] = new(Silver, """<path class="t" d="M21 8L7 18L13 32L18 29V57H46V29L51 32L57 18L43 8C39 15 25 15 21 8Z"/><path d="M32 22V46M24 30H40"/>"""),
        ["inquisitors-plateskirt"] = new(Silver, """<path class="t" d="M20 7H44L55 57H9Z"/><path d="M18 17H46M32 17V57M25 17L21 57M39 17L43 57"/>"""),
        ["inquisitors-mace"] = new(Silver, """<path stroke-width="4" d="M10 57L36 29"/><path class="t" d="M36 29L30 16L41 6L57 8L58 23L48 34Z"/><path d="M36 29L57 8M30 16L48 34M41 6L58 23"/><path d="M8 50l8 8"/>"""),
        ["nightmare-staff"] = new(Pink, """<path stroke-width="4" d="M12 60L38 30"/><path class="t" d="M34 32C22 18 32 4 48 5C39 10 38 19 44 26C50 31 57 29 61 23C61 38 46 45 34 32Z"/><circle class="s" cx="51" cy="16" r="4"/>"""),
        ["harmonised-orb"] = Orb(Blue, """<path d="M16 35C21 25 27 25 32 35S43 45 48 35"/>"""),
        ["eldritch-orb"] = Orb(Green, """<path d="M17 34C24 24 40 24 47 34C40 44 24 44 17 34Z"/><circle class="s" cx="32" cy="34" r="4.5"/>"""),
        ["volatile-orb"] = Orb(Red, """<path class="s" d="M36 15L21 36H31L27 50L43 29H33Z"/>"""),
        ["little-nightmare"] = new(Pink, """<path class="t" d="M14 30C14 12 50 12 50 30V54L42 48L37 56L32 49L27 56L22 48L14 54Z"/><path d="M18 18L10 6M46 18L54 6M22 31C24 35 28 35 30 31M34 31C36 35 40 35 42 31"/>"""),
        ["phosanis-nightmare"] = new(Pink, """<path class="t" d="M42 6C24 6 10 18 10 34C10 48 22 58 38 58C30 52 26 44 26 34C26 22 32 12 42 6Z"/><path d="M36 32C41 38 51 38 56 32M39 36l-3 5M46 37v6M53 36l3 5"/><path class="s" d="M52 10l1.5 4.5L58 16l-4.5 1.5L52 22l-1.5-4.5L46 16l4.5-1.5Z"/>"""),

        // Desert Treasure II
        ["magus-vestige"] = Vestige(Blue, """<path class="s" d="M32 27l3 8 8 3-8 3-3 8-3-8-8-3 8-3Z"/>"""),
        ["venator-vestige"] = Vestige(Green, """<path d="M24 47L40 31M40 31H32M40 31V39"/>"""),
        ["bellator-vestige"] = Vestige(Orange, """<path d="M32 29V49M26 43H38"/>"""),
        ["ultor-vestige"] = Vestige(Red, """<path d="M25 31L22 43M33 30L30 46M41 31L38 43"/>"""),
        ["magus-vestige-gold-ring"] = GoldRing,
        ["venator-vestige-gold-ring"] = GoldRing,
        ["bellator-vestige-gold-ring"] = GoldRing,
        ["ultor-vestige-gold-ring"] = GoldRing,
        ["eye-of-the-duke"] = new(Red, """<path class="t" d="M4 32C16 12 48 12 60 32C48 52 16 52 4 32Z"/><circle cx="32" cy="32" r="12"/><path class="s" d="M32 22C36 28 36 36 32 42C28 36 28 28 32 22Z"/>"""),
        ["leviathans-lure"] = new(Teal, """<path d="M12 58C8 30 18 8 40 10C48 11 51 17 50 24"/><circle class="t" cx="49" cy="35" r="10"/><circle class="s" cx="49" cy="35" r="4"/><path d="M34 35h-4M49 50v5M38 46l-3 4M60 46l2 3"/>"""),
        ["sirens-staff"] = new(Teal, """<path stroke-width="4" d="M32 62V38"/><path d="M32 38C14 34 12 18 20 5C22 16 26 22 32 24C38 22 42 16 44 5C52 18 50 34 32 38Z" class="t"/><path stroke-width="2" d="M26 24V34M32 26V36M38 24V34"/>"""),
        ["executioners-axe-head"] = new(Silver, """<path class="t" d="M20 18L36 22C42 20 48 14 52 6C60 22 60 42 52 58C48 50 42 44 36 42L20 46Z"/><path d="M8 18H20V46H8Z"/><path d="M46 20C49 28 49 36 46 44"/>"""),
        ["chromium-ingot"] = new(Silver, """<path class="t" d="M6 44L16 26H50L58 44Z"/><path d="M6 44V52H58V44M16 26L22 18H44L50 26"/><path d="M24 35H40"/>"""),
        ["virtus-mask"] = new(Purple, """<path class="t" d="M32 5C48 9 53 24 50 40L32 59L14 40C11 24 16 9 32 5Z"/><path d="M20 29L29 33M44 29L35 33M32 38V48"/><path d="M22 14C28 20 36 20 42 14"/>"""),
        ["virtus-robe-top"] = new(Purple, """<path class="t" d="M22 7L8 20L4 44L15 46L19 32V57H45V32L49 46L60 44L56 20L42 7L32 20Z"/><path d="M32 20V57"/>"""),
        ["virtus-robe-bottom"] = new(Purple, """<path class="t" d="M21 7H43L54 54C46 59 40 53 32 58C24 53 18 59 10 54Z"/><path d="M20 15H44M32 15V56"/>"""),
        ["baron"] = new(Red, """<path class="t" d="M10 56C8 38 16 28 32 28S56 38 54 56Z"/><path class="s" d="M18 27L15 8L25 16L32 5L39 16L49 8L46 27C38 23 26 23 18 27Z"/><circle class="s" cx="24" cy="42" r="3"/><circle class="s" cx="40" cy="42" r="3"/><path d="M26 51H38"/>"""),
        ["duke-sucellus"] = new(Red, """<path class="t" d="M10 44L5 16L20 29L32 9L44 29L59 16L54 44Z"/><path d="M10 54H54"/><circle class="s" cx="32" cy="35" r="4"/><circle class="s" cx="19" cy="38" r="2.5"/><circle class="s" cx="45" cy="38" r="2.5"/>"""),
        ["lilviathan"] = new(Teal, """<path class="t" d="M12 40C12 20 26 14 38 18C52 22 54 36 44 40C36 43 30 36 36 31"/><path d="M12 40C10 52 18 58 28 56S46 50 56 56"/><circle class="s" cx="24" cy="28" r="3"/><path d="M30 15l3-9 6 10"/>"""),
        ["the-leviathan"] = new(Teal, """<path class="t" d="M6 42C10 18 30 8 58 14L46 24L56 28L42 33L48 40C34 40 26 44 22 54Z"/><circle class="s" cx="33" cy="22" r="3"/><path d="M4 58C10 53 16 53 22 58S34 63 40 58S52 53 60 58"/>"""),
        ["wisp"] = new(Blue, """<path class="t" d="M34 4C36 16 52 24 52 40C52 52 43 60 32 60S12 52 12 40C12 30 20 26 21 15C27 18 30 14 34 4Z"/><circle class="s" cx="25" cy="40" r="3"/><circle class="s" cx="39" cy="40" r="3"/><path d="M28 49C30 51 34 51 36 49"/>"""),
        ["the-whisperer"] = new(Blue, """<path class="t" d="M20 58C8 48 6 24 18 12C28 3 40 8 41 20L46 31L40 34V42C40 47 36 48 30 47V58"/><circle class="s" cx="30" cy="23" r="3"/><path d="M48 38C51 41 51 45 48 48M54 34C60 40 60 47 54 53"/>"""),
        ["butch"] = new(Orange, """<path class="t" d="M14 24H50V50C50 55 46 58 41 58H23C18 58 14 55 14 50Z"/><path d="M10 24H54M18 24C18 4 46 4 46 24"/><circle class="s" cx="25" cy="36" r="3"/><circle class="s" cx="39" cy="36" r="3"/><path d="M24 48H40M29 45v6M35 45v6"/>"""),
        ["vardorvis"] = new(Orange, """<path stroke-width="4" d="M32 4V61"/><path class="t" d="M32 12C24 14 16 10 10 5C4 18 4 30 10 42C16 36 24 32 32 34Z"/><path class="t" d="M32 12C40 14 48 10 54 5C60 18 60 30 54 42C48 36 40 32 32 34Z"/>"""),

        // Araxxor
        ["noxious-pommel"] = new(Green, """<path stroke-width="5" d="M50 12L32 32"/><circle class="t" cx="22" cy="43" r="14"/><circle class="s" cx="22" cy="43" r="4"/><path d="M40 14l10 9"/>"""),
        ["noxious-point"] = new(Green, """<path class="t" d="M58 6L46 36L28 38L26 20Z"/><path d="M58 6L34 30M27 37L8 57"/>"""),
        ["noxious-blade"] = new(Green, """<path class="t" d="M12 58C8 28 24 8 56 5C48 13 46 19 50 27C38 26 26 36 24 54Z"/><path d="M19 47C20 32 30 20 42 16"/>"""),
        ["araxyte-fang"] = new(Green, """<path class="t" d="M14 7H42C44 30 38 48 20 59C27 44 22 28 14 7Z"/><path d="M17 16H42"/><path class="s" d="M48 44C52 50 53 53 53 55A5 5 0 0 1 43 55C43 53 44 50 48 44Z"/>"""),
        ["nid"] = new(Green, """<circle class="t" cx="32" cy="36" r="16"/><path d="M18 28L8 18V8M46 28L56 18V8M16 38H5M48 38H59M20 48L11 58M44 48L53 58"/><circle class="s" cx="26" cy="33" r="3"/><circle class="s" cx="38" cy="33" r="3"/><path d="M29 43v4M35 43v4"/>"""),
        ["araxxor"] = new(Green, """<ellipse class="t" cx="32" cy="24" rx="13" ry="15"/><circle class="s" cx="32" cy="45" r="7"/><path d="M20 20L8 12L4 24M19 28L6 30L3 44M24 41L12 44L10 59M44 20L56 12L60 24M45 28L58 30L61 44M40 41L52 44L54 59"/>"""),

        // Skills
        ["Attack"] = new(Red, """<path class="t" d="M56 6L54 18L28 44L20 36L46 10Z"/><path d="M14 34L30 50M22 42L9 55M6 52l6 6"/>"""),
        ["Hitpoints"] = new(Red, """<path class="t" d="M32 57C10 42 5 30 8 20C12 8 27 8 32 20C37 8 52 8 56 20C59 30 54 42 32 57Z"/>"""),
        ["Mining"] = new(Silver, """<path stroke-width="4" d="M12 57L41 24"/><path class="s" d="M20 7C38 5 56 19 59 42C49 28 37 19 20 15Z"/>"""),
        ["Strength"] = new(Green, """<path stroke-width="5" d="M20 32H44"/><path class="t" d="M12 16H20V48H12ZM44 16H52V48H44Z"/><path d="M6 24V40M58 24V40"/>"""),
        ["Agility"] = new(Blue, """<path class="t" d="M20 12H36V30L54 40C58 42 58 50 58 52H14C14 40 20 34 20 12Z"/><path d="M36 30L30 34M42 34L36 38M14 45H58M14 18H5M13 26H7"/>"""),
        ["Smithing"] = new(Silver, """<path class="t" d="M4 16H50V20H60C58 30 50 32 42 34V42H48V52H18V42H24V34C14 33 6 27 4 16Z"/>"""),
        ["Defence"] = new(Blue, """<path class="t" d="M32 5L55 13V30C55 45 45 54 32 60C19 54 9 45 9 30V13Z"/><path d="M32 5V60M9 28H55"/>"""),
        ["Herblore"] = new(Green, """<path class="t" d="M25 6H39V22L53 48C56 54 53 58 47 58H17C11 58 8 54 11 48L25 22Z"/><path d="M21 6H43M16 39H48"/><circle class="s" cx="27" cy="48" r="2.5"/><circle class="s" cx="37" cy="46" r="3.5"/>"""),
        ["Fishing"] = new(Blue, """<path class="t" d="M5 32C16 15 36 15 47 32C36 49 16 49 5 32Z"/><path class="t" d="M47 32L60 20V44Z"/><circle class="s" cx="18" cy="29" r="3"/><path d="M29 24C32 29 32 35 29 40"/>"""),
        ["Ranged"] = new(Green, """<path stroke-width="4" d="M20 6C50 10 54 54 20 58"/><path stroke-width="2" d="M20 6V58"/><path d="M6 32H58M58 32L50 26M58 32L50 38M6 32l5-5M6 32l5 5"/>"""),
        ["Thieving"] = new(Purple, """<path class="t" d="M4 22C14 18 24 18 32 23C40 18 50 18 60 22C60 40 52 47 43 45C37 44 35 38 32 38S27 44 21 45C12 47 4 40 4 22Z"/><path d="M14 30C18 27 22 28 25 32M50 30C46 27 42 28 39 32"/>"""),
        ["Cooking"] = new(Orange, """<path class="t" d="M10 28H54V46C54 53 49 57 43 57H21C15 57 10 53 10 46Z"/><path d="M5 28H59M22 19C18 14 26 12 22 6M33 19C29 14 37 12 33 6M44 19C40 14 48 12 44 6"/>"""),
        ["Prayer"] = new(Gold, """<path class="s" d="M32 14L36.5 27.5L50 32L36.5 36.5L32 50L27.5 36.5L14 32L27.5 27.5Z"/><path d="M32 4V8M32 56V60M4 32H8M56 32H60M12 12l3 3M52 12l-3 3M12 52l3-3M52 52l-3-3"/>"""),
        ["Crafting"] = new(Brown, """<circle cx="16" cy="48" r="9"/><circle cx="48" cy="48" r="9"/><path stroke-width="4" d="M22 41L46 6M42 41L18 6"/>"""),
        ["Firemaking"] = new(Orange, """<path class="t" d="M34 4C38 18 54 24 52 42C51 52 43 59 32 59S13 52 12 41C11 32 18 27 20 18C25 21 27 25 27 28C33 22 36 14 34 4Z"/><path class="s" d="M32 36C39 42 40 46 39 50C38 54 35 56 32 56S26 54 25 50C24 46 28 43 32 36Z"/>"""),
        ["Magic"] = new(Blue, """<path class="t" d="M16 46L30 8C36 6 42 9 47 14L39 16L48 46Z"/><path class="t" d="M4 50C14 44 50 44 60 50C50 59 14 59 4 50Z"/><path class="s" d="M32 24l2 5 5 2-5 2-2 5-2-5-5-2 5-2Z"/>"""),
        ["Fletching"] = new(Teal, """<path class="t" d="M10 54C8 30 24 8 56 6C56 36 38 54 14 50Z"/><path d="M6 58L44 18M22 41V29M31 32V21M24 40H38M33 30H46"/>"""),
        ["Woodcutting"] = new(Brown, """<path stroke-width="4" d="M14 60L40 14"/><path class="t" d="M34 10L50 19L44 30C52 34 58 34 62 31C60 15 50 4 34 2C31 5 31 8 34 10Z" transform="translate(-4 3)"/>"""),
        ["Runecraft"] = new(Silver, """<path class="t" d="M18 8L46 6L58 26L52 50L30 58L9 48L6 24Z"/><path d="M32 18V46M32 18L43 28L32 34M32 32L22 24"/>"""),
        ["Slayer"] = new(Silver, """<path class="t" d="M32 5C15 5 7 17 8 30C9 38 14 40 17 43V56H47V43C50 40 55 38 56 30C57 17 49 5 32 5Z"/><circle class="s" cx="23" cy="29" r="6"/><circle class="s" cx="41" cy="29" r="6"/><path d="M32 37v4M27 48v8M37 48v8"/>"""),
        ["Farming"] = new(Green, """<path d="M32 60V28"/><path class="t" d="M32 38C14 40 6 28 6 14C22 13 32 22 32 38Z"/><path class="t" d="M32 28C32 14 42 5 58 6C59 20 48 30 32 28Z"/><path d="M16 60H48"/>"""),
        ["Construction"] = new(Brown, """<path class="t" d="M12 30V57H52V30"/><path stroke-width="4" d="M5 34L32 8L59 34"/><path d="M26 57V41H38V57"/>"""),
        ["Hunter"] = new(Orange, """<path class="t" d="M32 30C42 30 50 40 49 49C48 58 39 55 32 55S16 58 15 49C14 40 22 30 32 30Z"/><ellipse class="s" cx="24" cy="15" rx="5" ry="8"/><ellipse class="s" cx="40" cy="15" rx="5" ry="8"/><ellipse class="s" cx="10" cy="29" rx="5" ry="7"/><ellipse class="s" cx="54" cy="29" rx="5" ry="7"/>"""),
        ["Sailing"] = new(Teal, """<path class="t" d="M6 44H58C55 54 49 58 42 58H20C13 58 8 53 6 44Z"/><path d="M31 44V4"/><path class="t" d="M31 6C44 12 52 24 53 36H31Z"/><path class="t" d="M25 16C16 22 11 29 10 36H25Z"/>""")
    };
}
