using Archeolog.Engine.Model;
using Godot;

namespace Archeolog.Desktop;

/// <summary>What a scan has said, on a small label. It uses a word, because colour alone must not carry the meaning.</summary>
internal sealed partial class MarkNode(Reading reading) : Node2D
{
    private const int FontSize = 22;

    public override void _Draw()
    {
        var text = $"{reading}".ToUpperInvariant();
        var size = Look.Bold.GetStringSize(text, fontSize: FontSize) + new Vector2(16, 2);
        DrawStyleBox(Look.Box(Look.Of(reading), 8, 0, Look.Paper), new Rect2(-size / 2, size));
        DrawString(Look.Bold, new Vector2(8 - size.X / 2, FontSize * .33f), text, fontSize: FontSize, modulate: Look.Paper);
    }
}
