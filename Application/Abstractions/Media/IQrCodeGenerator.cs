namespace Application.Abstractions.Media;

/// <summary>Renders QR codes (ticket codes for check-in at the entrance).</summary>
public interface IQrCodeGenerator
{
    /// <summary>PNG image of the QR code. <paramref name="pixelsPerModule"/> controls the size.</summary>
    byte[] GeneratePng(string content, int pixelsPerModule = 10);
}
