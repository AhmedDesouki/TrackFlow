namespace TrackFlow.Application.Projects.Exceptions;

public sealed class DuplicateProjectNameException : Exception
{
    public DuplicateProjectNameException()
    {
    }

    public DuplicateProjectNameException(string name)
        : base($"A project with name '{name}' already exists under this client.")
    {
    }

    public DuplicateProjectNameException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
