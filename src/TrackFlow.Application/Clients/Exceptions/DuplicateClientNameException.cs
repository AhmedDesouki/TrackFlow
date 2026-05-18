namespace TrackFlow.Application.Clients.Exceptions;

public sealed class DuplicateClientNameException : Exception
{
    public DuplicateClientNameException(string name)
        : base($"Client with name '{name}' already exists for this user.")
    {
    }
}
