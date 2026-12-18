namespace SariKonek.Web.Services.Contracts;

public sealed record OrderLineRequest(
    Guid ProductId,
    int Quantity);