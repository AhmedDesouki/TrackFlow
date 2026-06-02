namespace TrackFlow.Application.Projects.Exceptions;

public sealed class AssigneeNotInTeamException : Exception
{
    public AssigneeNotInTeamException() { }
    public AssigneeNotInTeamException(string message) : base(message) { }
    public AssigneeNotInTeamException(string message, Exception innerException) : base(message, innerException) { }
}
