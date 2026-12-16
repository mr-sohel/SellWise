namespace SellWise.Application.Common.Models;

/// <summary>A success/failure result for commands that return no value.</summary>
public sealed class Result : IResultResponse<Result>
{
    private static readonly Result SuccessResult = new(true, Array.Empty<Error>());

    private Result(bool isSuccess, IReadOnlyList<Error> errors)
    {
        IsSuccess = isSuccess;
        Errors = errors;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public IReadOnlyList<Error> Errors { get; }

    public static Result Success() => SuccessResult;

    public static Result Failure(Error error) => new(false, new[] { error });

    public static Result Failure(IEnumerable<Error> errors) => new(false, errors.ToArray());

    public static Result FromErrors(IReadOnlyList<Error> errors) =>
        errors.Count == 0 ? Success() : new(false, errors);
}
