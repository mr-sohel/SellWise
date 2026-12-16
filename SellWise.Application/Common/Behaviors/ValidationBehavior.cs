using Cortex.Mediator;
using Cortex.Mediator.Behaviors;
using FluentValidation;
using SellWise.Application.Common.Models;

namespace SellWise.Application.Common.Behaviors;

/// <summary>
/// Runs FluentValidation validators before the handler. On failure it returns a failed
/// <see cref="Result"/> / <see cref="Result{T}"/> instead of throwing, so MVC can map the
/// errors straight back to ModelState.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IResultResponse<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators) =>
        _validators = validators;

    public async Task<TResponse> HandleAsync(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(
            _validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

        var errors = results
            .SelectMany(result => result.Errors)
            .Where(failure => failure != null)
            .Select(failure => new Error(
                failure.ErrorCode ?? "Validation",
                failure.ErrorMessage,
                string.IsNullOrWhiteSpace(failure.PropertyName) ? null : failure.PropertyName))
            .ToList();

        return errors.Count > 0
            ? TResponse.FromErrors(errors)
            : await next();
    }
}
