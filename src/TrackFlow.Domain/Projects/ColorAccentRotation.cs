namespace TrackFlow.Domain.Projects;

public static class ColorAccentRotation
{
    private static readonly string[] Palette = ["violet", "amber", "emerald", "sky", "rose", "slate"];

    public static string NextAvailable(IReadOnlyList<string> existingForClient)
    {
        ArgumentNullException.ThrowIfNull(existingForClient);

        foreach (var color in Palette)
        {
            if (!existingForClient.Contains(color, StringComparer.Ordinal))
                return color;
        }

        return Palette[existingForClient.Count % Palette.Length];
    }
}
