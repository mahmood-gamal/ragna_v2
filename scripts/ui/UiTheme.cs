using Godot;

namespace Game.Ui;

/// <summary>One shared Theme for the HUD, built in code: dark translucent panels with a thin light border.</summary>
public static class UiTheme
{
    public static readonly Color PanelColor = new(0.07f, 0.09f, 0.16f, 0.86f);
    public static readonly Color BorderColor = new(0.62f, 0.68f, 0.86f, 0.9f);
    public static readonly Color TextColor = new(0.93f, 0.94f, 0.98f);
    public static readonly Color MutedText = new(0.68f, 0.72f, 0.82f);
    public static readonly Color HpColor = new(0.86f, 0.25f, 0.25f);
    public static readonly Color SpColor = new(0.25f, 0.5f, 0.92f);
    public static readonly Color ExpColor = new(0.95f, 0.78f, 0.25f);

    private static Theme? _theme;

    public static Theme Get() => _theme ??= Build();

    public static StyleBoxFlat Box(Color fill, Color border, int borderWidth = 1, int radius = 4, int padding = 6)
    {
        var box = new StyleBoxFlat
        {
            BgColor = fill,
            BorderColor = border,
            CornerDetail = 4,
        };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(radius);
        box.SetContentMarginAll(padding);
        return box;
    }

    /// <summary>Gives a ProgressBar a flat colored fill on a dark track.</summary>
    public static void StyleBar(ProgressBar bar, Color fill)
    {
        bar.AddThemeStyleboxOverride("background", Box(new Color(0.02f, 0.02f, 0.05f, 0.9f), new Color(0, 0, 0, 0.6f), 1, 2, 0));
        bar.AddThemeStyleboxOverride("fill", Box(fill, fill.Lightened(0.25f), 0, 2, 0));
        bar.ShowPercentage = false;
    }

    private static Theme Build()
    {
        var theme = new Theme { DefaultFontSize = 14 };
        var panel = Box(PanelColor, BorderColor);
        theme.SetStylebox("panel", "PanelContainer", panel);
        theme.SetStylebox("panel", "Panel", panel);
        theme.SetStylebox("panel", "TooltipPanel", Box(new Color(0.04f, 0.05f, 0.1f, 0.95f), BorderColor, padding: 6));

        var button = Box(new Color(0.18f, 0.22f, 0.36f), new Color(0.45f, 0.52f, 0.75f), radius: 3, padding: 2);
        theme.SetStylebox("normal", "Button", button);
        theme.SetStylebox("hover", "Button", Box(new Color(0.26f, 0.32f, 0.5f), new Color(0.7f, 0.76f, 0.95f), radius: 3, padding: 2));
        theme.SetStylebox("pressed", "Button", Box(new Color(0.12f, 0.15f, 0.26f), new Color(0.45f, 0.52f, 0.75f), radius: 3, padding: 2));
        theme.SetStylebox("disabled", "Button", Box(new Color(0.12f, 0.13f, 0.18f, 0.7f), new Color(0.3f, 0.32f, 0.4f), radius: 3, padding: 2));
        theme.SetStylebox("focus", "Button", new StyleBoxEmpty());

        foreach (var type in new[] { "Label", "Button", "RichTextLabel" })
            theme.SetColor(type == "RichTextLabel" ? "default_color" : "font_color", type, TextColor);
        theme.SetColor("font_disabled_color", "Button", MutedText);
        theme.SetColor("font_outline_color", "Label", new Color(0, 0, 0, 0.8f));
        theme.SetConstant("outline_size", "Label", 0);
        return theme;
    }
}
