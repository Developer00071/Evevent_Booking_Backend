using Application.Abstractions.Media;
using QRCoder;

namespace Infrastructure.Media;

/// <summary>QR codes with QRCoder: error correction level Q (~25% of the code can be damaged or covered).</summary>
public sealed class QrCodeGenerator : IQrCodeGenerator
{
    public byte[] GeneratePng(string content, int pixelsPerModule = 10)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(pixelsPerModule);
    }
}
