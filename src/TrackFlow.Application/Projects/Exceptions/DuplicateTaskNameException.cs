namespace TrackFlow.Application.Projects.Exceptions;

public sealed class DuplicateTaskNameException : Exception
{
    public DuplicateTaskNameException() { }
    public DuplicateTaskNameException(string message) : base(message) { }
    public DuplicateTaskNameException(string message, Exception innerException) : base(message, innerException) { }
}
