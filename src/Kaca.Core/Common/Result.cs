namespace Kaca.Core.Common;

/// <summary>Rezultat operacije brez vrednosti.</summary>
public readonly struct Result
{
    private readonly string? _error;

    private Result(bool isSuccess, string? error)
    {
        IsSuccess = isSuccess;
        _error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public string Error => _error ?? string.Empty;

    public static Result Ok() => new(true, null);

    public static Result Fail(string error) => new(false, error ?? "Neznana napaka.");
}

/// <summary>Rezultat operacije z vrednostjo ali opisno napako.</summary>
public readonly struct Result<T>
{
    private readonly T? _value;
    private readonly string? _error;

    private Result(bool isSuccess, T? value, string? error)
    {
        IsSuccess = isSuccess;
        _value = value;
        _error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Uspešna vrednost ni na voljo: {Error}");

    public string Error => _error ?? string.Empty;

    public static Result<T> Ok(T value) => new(true, value, null);

    public static Result<T> Fail(string error) => new(false, default, error ?? "Neznana napaka.");
}

/// <summary>Rezultat operacije z vrednostjo ali tipizirano napako.</summary>
public readonly struct Result<T, TError>
    where TError : notnull
{
    private readonly T? _value;
    private readonly TError? _error;

    private Result(bool isSuccess, T? value, TError? error)
    {
        IsSuccess = isSuccess;
        _value = value;
        _error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Uspešna vrednost ni na voljo: {Convert.ToString(Error, System.Globalization.CultureInfo.InvariantCulture)}");

    public TError Error => _error!;

    public static Result<T, TError> Ok(T value) => new(true, value, default);

    public static Result<T, TError> Fail(TError error) => new(false, default, error);
}
