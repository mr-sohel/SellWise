namespace SellWise.Application.Common.Models;

/// <summary>A success/failure result that carries a value on success.</summary>
public sealed class Result<T> {
    private readonly T? _value;

    private Result(bool isSuccess, T? value, IReadOnlyList<Error> errors) {
        IsSuccess = isSuccess;
        _value = value;
        Errors = errors;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public IReadOnlyList<Error> Errors { get; }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    public static Result<T> Success(T value) => new(true, value, Array.Empty<Error>());

    public static Result<T> Failure(Error error) => new(false, default, [error]);

    public static Result<T> Failure(IEnumerable<Error> errors) => new(false, default, errors.ToArray());

    public static implicit operator Result<T>(T value) => Success(value);
}
