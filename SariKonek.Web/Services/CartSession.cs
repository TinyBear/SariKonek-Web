using System.Text.Json;

namespace SariKonek.Web.Services;

public sealed class CartSession
{
    private const string SessionKey = "SariKonek.Cart";

    public sealed record CartState(
        Guid StoreId,
        Dictionary<Guid, int> Quantities);

    public static CartState? Get(ISession session)
    {
        var json = session.GetString(SessionKey);
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<CartState>(json);
        }
        catch (JsonException)
        {
            session.Remove(SessionKey);
            return null;
        }
    }

    public static void Set(ISession session, CartState state)
    {
        session.SetString(SessionKey, JsonSerializer.Serialize(state));
    }

    public static void Clear(ISession session) => session.Remove(SessionKey);
}