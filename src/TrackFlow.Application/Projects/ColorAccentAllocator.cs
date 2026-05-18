using TrackFlow.Domain.Projects;

namespace TrackFlow.Application.Projects;

public sealed class ColorAccentAllocator : IColorAccentAllocator
{
    public string Allocate(IEnumerable<string> existingColorsForClient)
    {
        ArgumentNullException.ThrowIfNull(existingColorsForClient);
        var existing = existingColorsForClient.ToList();
        return ColorAccentRotation.NextAvailable(existing);
    }
}
