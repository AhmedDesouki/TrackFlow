namespace TrackFlow.Application.Projects;

public interface IColorAccentAllocator
{
    string Allocate(IReadOnlyList<string> activeColorsUnderClient);
}
