namespace SellWise.Application.Common.Models;

/// <summary>
/// Lets the validation pipeline behavior build a failed response without reflection or
/// exception-based control flow. Both <see cref="Result"/> and <see cref="Result{T}"/> implement it.
/// </summary>
public interface IResultResponse<TSelf> where TSelf : IResultResponse<TSelf>
{
    static abstract TSelf FromErrors(IReadOnlyList<Error> errors);
}
