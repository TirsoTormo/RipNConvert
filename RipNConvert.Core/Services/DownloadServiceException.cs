namespace RipNConvert.Core.Services;

/// <summary>Error con un mensaje ya apto para mostrar al usuario (URL inválida, vídeo privado, sin conexión, ffmpeg ausente, etc.).</summary>
public class DownloadServiceException : Exception
{
    public DownloadServiceException(string message) : base(message) { }

    public DownloadServiceException(string message, Exception inner) : base(message, inner) { }
}
