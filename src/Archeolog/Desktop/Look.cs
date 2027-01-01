using Archeolog.Engine.Model;
using Godot;

namespace Archeolog.Desktop;

/// <summary>Colours, fonts and pictures of the game.</summary>
internal static class Look
{
    public static readonly Color Ink = new("2a2531"), Paper = new("f7efdc"), Night = new("17142a"), Gold = new("e8b64c"), Danger = new("c2362f"), Faded = new("6d6472");
    private static readonly Color[] Players = [new("1f6f8b"), new("b5651d")];

    public static Font Title { get; } = Load("Alegreya", weight: 700);
    public static Font Body { get; } = Load("AlegreyaSans-Regular");
    public static Font Bold { get; } = Load("AlegreyaSans-Bold");

    public static Color Player(int id) => Players[id];

    public static Color Of(Reading reading) => reading switch
    {
        Reading.Hot => Danger,
        Reading.Warm => new("a05a00"),
        _ => new("1f5f9b"),
    };

    public static Texture2D Art(string name) => GD.Load<Texture2D>($"res://Art/{name}.webp");

    /// <summary>The explorer of each player.</summary>
    public static Texture2D Portrait(int playerId) => Art($"explorer-{playerId + 1}");

    public static StyleBoxFlat Box(Color fill, int radius, int padding, Color? border = null)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border ?? fill };
        box.SetCornerRadiusAll(radius);
        box.SetContentMarginAll(padding);
        box.SetBorderWidthAll(border is null ? 0 : 3);
        return box;
    }

    /// <summary>These fonts have old-style digits, where 0 looks like the letter o, so the modern ones are switched on.</summary>
    private static FontVariation Load(string name, int? weight = null)
    {
        var tags = TextServerManager.GetPrimaryInterface();
        var font = new FontVariation { BaseFont = GD.Load<FontFile>($"res://Fonts/{name}.ttf"), OpentypeFeatures = new Godot.Collections.Dictionary { [tags.NameToTag("lnum")] = 1 } };
        if (weight is { } value)
            font.VariationOpentype = new Godot.Collections.Dictionary { [tags.NameToTag("wght")] = value };
        return font;
    }
}
