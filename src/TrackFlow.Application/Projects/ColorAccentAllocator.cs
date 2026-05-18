namespace TrackFlow.Application.Projects;

public sealed class ColorAccentAllocator : IColorAccentAllocator
{
    private readonly IReadOnlyList<string> _palette;

    public ColorAccentAllocator(IReadOnlyList<string> palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _palette = palette;
    }

    public string Allocate(IReadOnlyList<string> activeColorsUnderClient)
    {
        ArgumentNullException.ThrowIfNull(activeColorsUnderClient);

        foreach (var color in _palette)
        {
            if (!activeColorsUnderClient.Contains(color, StringComparer.Ordinal))
                return color;
        }

        return _palette[activeColorsUnderClient.Count % _palette.Count];
    }
}
