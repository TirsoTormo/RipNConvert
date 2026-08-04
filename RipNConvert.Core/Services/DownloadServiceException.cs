namespace RipNConvert.Core.Services;

/// <summary>An error with a message already fit to show to the user (invalid URL, private video, no connection, missing ffmpeg, etc.).</summary>
public class DownloadServiceException : Exception
{
    public DownloadServiceException(string message) : base(message) { }

    public DownloadServiceException(string message, Exception inner) : base(message, inner) { }
}
