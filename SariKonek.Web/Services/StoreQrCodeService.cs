using QRCoder;

namespace SariKonek.Web.Services;

public sealed class StoreQrCodeService : IStoreQrCodeService
{
    public byte[] GeneratePng(string payload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);

        using var generator = new QRCodeGenerator();
        using var qrCodeData = generator.CreateQrCode(
            payload,
            QRCodeGenerator.ECCLevel.Q);

        var pngQrCode = new PngByteQRCode(qrCodeData);
        return pngQrCode.GetGraphic(pixelsPerModule: 12);
    }
}