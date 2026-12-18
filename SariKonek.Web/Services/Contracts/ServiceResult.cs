namespace SariKonek.Web.Services.Contracts;

public sealed record ServiceResult<T>(
    bool Succeeded,
    T? Value,
    string? Error)
{
    public static ServiceResult<T> Success(T value)
    {
        return new ServiceResult<T>(
            Succeeded: true,
            Value: value,
            Error: null);
    }

    public static ServiceResult<T> Failure(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);

        return new ServiceResult<T>(
            Succeeded: false,
            Value: default,
            Error: error);
    }
}