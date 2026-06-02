namespace TrackFlow.Application.Clients.Exceptions;

public sealed class DuplicateClientNameException : Exception
{
    public DuplicateClientNameException()
    {
    }

    public DuplicateClientNameException(string name)
        : base($"Client with name '{name}' already exists for this user.")
    {
    }

    public DuplicateClientNameException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
