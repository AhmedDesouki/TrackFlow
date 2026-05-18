namespace TrackFlow.Application.Projects;

public interface IColorAccentAllocator
{
    string Allocate(IEnumerable<string> existingColorsForClient);
}
