namespace file_deduplicator.Models;

public record Result(bool IsSuccess, string? ErrorMessage)
{
    public static Result Success() => new(true, null);
    public static Result Error(string error) => new(false, error ?? throw new ArgumentNullException(nameof(error)));

    public static implicit operator Result(string error) => Error(error);
}

public record Result<T> : Result
{
    public T? Value { get; }

    private Result(T value) : base(true, null)
    {
        Value = value;
    }

    private Result(string error) : base(false, error) { }

    public static implicit operator Result<T>(T value) => new(value);
    public static implicit operator Result<T>(string error) => new(error);
}