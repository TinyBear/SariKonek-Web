using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using SariKonek.Web.Services;

namespace SariKonek.Tests;

[TestFixture]
public sealed class CartSessionTests
{
    [Test]
    public void Set_ThenGet_RestoresStoreAndQuantities()
    {
        var session = new TestSession();
        var storeId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var state = new CartSession.CartState(
            storeId,
            new Dictionary<Guid, int> { [productId] = 3 });

        CartSession.Set(session, state);
        var restored = CartSession.Get(session);

        Assert.That(restored, Is.Not.Null);
        Assert.That(restored!.StoreId, Is.EqualTo(storeId));
        Assert.That(restored.Quantities[productId], Is.EqualTo(3));
    }

    [Test]
    public void Clear_RemovesCartState()
    {
        var session = new TestSession();
        var state = new CartSession.CartState(
            Guid.NewGuid(),
            new Dictionary<Guid, int> { [Guid.NewGuid()] = 1 });

        CartSession.Set(session, state);
        CartSession.Clear(session);

        Assert.That(CartSession.Get(session), Is.Null);
    }

    [Test]
    public void Get_WithMalformedJson_ClearsInvalidSessionValue()
    {
        var session = new TestSession();
        session.SetString("SariKonek.Cart", "{not-valid-json");

        var result = CartSession.Get(session);

        Assert.That(result, Is.Null);
        Assert.That(session.GetString("SariKonek.Cart"), Is.Null);
    }

    [Test]
    public void Get_WithNoStoredValue_ReturnsNull()
    {
        var session = new TestSession();

        var result = CartSession.Get(session);

        Assert.That(result, Is.Null);
    }

    [Test]
    public void Get_AfterRemove_ReturnsNull()
    {
        var session = new TestSession();
        var state = new CartSession.CartState(
            Guid.NewGuid(),
            new Dictionary<Guid, int> { [Guid.NewGuid()] = 1 });

        CartSession.Set(session, state);
        session.Remove("SariKonek.Cart");

        var result = CartSession.Get(session);

        Assert.That(result, Is.Null);
    }

    private sealed class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();

        public bool IsAvailable => true;
        public string Id { get; } = Guid.NewGuid().ToString("N");
        public IEnumerable<string> Keys => _store.Keys;

        public void Clear() => _store.Clear();

        public Task CommitAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task LoadAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public void Remove(string key) => _store.Remove(key);

        public void Set(string key, byte[] value)
            => _store[key] = value.ToArray();

        public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value)
        {
            if (_store.TryGetValue(key, out var stored))
            {
                value = stored.ToArray();
                return true;
            }

            value = null;
            return false;
        }
    }
}