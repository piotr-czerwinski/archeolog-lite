using Godot;

namespace Archeolog.Desktop;

/// <summary>Short ways to create the controls that every screen uses.</summary>
internal static class Ui
{
    public static Label Text(string text, int size = 24, Color? color = null, Font? font = null)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Look.Ink);
        label.AddThemeFontOverride("font", font ?? Look.Body);
        return label;
    }

    /// <summary>A button that never takes the keyboard, so Space always means a scan.</summary>
    public static Button Button(string text, Action onPressed)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 64) };
        button.AddThemeFontSizeOverride("font_size", 28);
        button.AddThemeFontOverride("font", Look.Bold);
        foreach (var state in (string[])["font_color", "font_hover_color", "font_pressed_color"])
            button.AddThemeColorOverride(state, Look.Ink);
        button.AddThemeColorOverride("font_disabled_color", Look.Faded);
        button.AddThemeStyleboxOverride("normal", Look.Box(Look.Gold, 10, 12, Look.Ink));
        button.AddThemeStyleboxOverride("hover", Look.Box(Look.Gold.Lightened(.35f), 10, 12, Look.Ink));
        button.AddThemeStyleboxOverride("pressed", Look.Box(Look.Gold.Darkened(.15f), 10, 12, Look.Ink));
        button.AddThemeStyleboxOverride("disabled", Look.Box(Look.Paper.Darkened(.08f), 10, 12, Look.Faded));
        button.Pressed += onPressed;
        return button;
    }

    public static PanelContainer Sheet(params ReadOnlySpan<Control> children)
    {
        var sheet = new PanelContainer();
        sheet.AddThemeStyleboxOverride("panel", Look.Box(Look.Paper, 16, 28, Look.Gold));
        sheet.AddChild(Column(children));
        return sheet;
    }

    public static VBoxContainer Column(params ReadOnlySpan<Control> children)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 14);
        foreach (var child in children)
            column.AddChild(child);
        return column;
    }
}
