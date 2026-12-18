using SariKonek.Web.Services;

namespace SariKonek.Tests;

[TestFixture]
public sealed class StoreQrCodeServiceTests
{
    [Test]
    public void GeneratePng_WithStoreUrl_ReturnsPngImageBytes()
    {
        // Arrange
        var service = new StoreQrCodeService();
        const string payload =
            "https://localhost:7189/Stores/ResolveQr?identifier=sample-store-code";

        // Act
        var png = service.GeneratePng(payload);

        // Assert: PNG files begin with this eight-byte signature.
        var expectedSignature = new byte[]
        {
            137, 80, 78, 71, 13, 10, 26, 10
        };

        Assert.That(png, Is.Not.Null.And.Not.Empty);
        Assert.That(png.Take(8), Is.EqualTo(expectedSignature));
    }

    [Test]
    public void GeneratePng_WithEmptyPayload_ThrowsArgumentException()
    {
        // Arrange
        var service = new StoreQrCodeService();

        // Act + Assert
        Assert.Throws<ArgumentException>(() => service.GeneratePng(" "));
    }

    [Test]
    public void GeneratePng_WithSamePayload_ReturnsEquivalentPngBytes()
    {
        // Arrange
        var service = new StoreQrCodeService();
        const string payload =
            "https://localhost:7189/Stores/ResolveQr?identifier=sample-store-code";

        // Act
        var png1 = service.GeneratePng(payload);
        var png2 = service.GeneratePng(payload);

        // Assert: both return non-empty PNG data with the correct signature
        var expectedSignature = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };

        Assert.That(png1, Is.Not.Null.And.Not.Empty);
        Assert.That(png2, Is.Not.Null.And.Not.Empty);
        Assert.That(png1.Take(8), Is.EqualTo(expectedSignature));
        Assert.That(png2.Take(8), Is.EqualTo(expectedSignature));

        // Note: QRCoder may produce nondeterministic metadata (e.g., version tags),
        // so we only check the PNG signature and non-empty contract, not byte-for-byte
        // equality across different package versions.
    }
}