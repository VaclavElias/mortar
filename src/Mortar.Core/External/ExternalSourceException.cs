namespace Mortar.Core;

/// <summary>
/// An external source could not be read: it did not answer, refused the token, or answered something else than
/// work items. The message is for the user.
/// </summary>
public sealed class ExternalSourceException : Exception
{
    public ExternalSourceException()
    {
    }

    public ExternalSourceException(string message) : base(message)
    {
    }

    public ExternalSourceException(string message, Exception innerException) : base(message, innerException)
    {
    }
}