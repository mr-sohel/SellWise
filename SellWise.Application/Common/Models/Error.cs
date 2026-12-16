namespace SellWise.Application.Common.Models;

/// <summary>A typed, user-facing failure. <paramref name="PropertyName"/> lets MVC map the
/// message back to a form field when one exists.</summary>
public sealed record Error(string Code, string Message, string? PropertyName = null)
{
    public static Error Validation(string message, string? propertyName = null) =>
        new("Validation", message, propertyName);

    public static Error NotFound(string message) => new("NotFound", message);

    public static Error Conflict(string message) => new("Conflict", message);

    public static Error Failure(string code, string message) => new(code, message);
}
