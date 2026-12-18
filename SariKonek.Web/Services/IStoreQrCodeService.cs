namespace SariKonek.Web.Services;

public interface IStoreQrCodeService
{
    byte[] GeneratePng(string payload);
}