namespace FitX.Client.Components;

/// <summary>
/// One row in a <see cref="DropdownSelect{TValue}"/>.
/// </summary>
/// <param name="Value">The bound value emitted via <c>ValueChanged</c>.</param>
/// <param name="Label">Primary text shown in the panel and inside the trigger button when selected.</param>
/// <param name="Icon">Optional Material Symbols glyph name.</param>
/// <param name="SubLabel">Optional secondary line (e.g. plan name beneath day name); also searchable.</param>
/// <param name="Disabled">Disables selection without hiding the row.</param>
public record DropdownOption<T>(
    T? Value,
    string Label,
    string? Icon = null,
    string? SubLabel = null,
    bool Disabled = false);
