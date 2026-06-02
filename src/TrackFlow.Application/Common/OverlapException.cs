namespace TrackFlow.Application.Common;

public sealed class OverlapException : Exception
{
    public OverlapException() : base("Time interval overlaps an existing entry or active timer.") { }
    public OverlapException(string message) : base(message) { }
    public OverlapException(string message, Exception innerException) : base(message, innerException) { }
}
