namespace Osrs.Web.Components.Shared;

/// <summary>One option in a <see cref="ChoiceGroup{T}"/>.</summary>
/// <param name="Icon">Key in <see cref="IconArt"/>. A group with icons is shown as pictures, otherwise as a row of buttons.</param>
/// <param name="Note">Small extra text, such as a level.</param>
public sealed record Choice<T>(T Value, string Text, string? Icon = null, string? Note = null);
