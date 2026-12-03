using FluentValidation.Results;

namespace Finance.Api.Common;

public static class ValidationExtensions
{
    public static Dictionary<string, string[]> ToErrorDictionary(this ValidationResult result) =>
        result.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

    /// <summary>Throws <see cref="BusinessValidationException"/> when the result has errors.</summary>
    public static void ThrowIfInvalid(this ValidationResult result)
    {
        if (!result.IsValid)
            throw new BusinessValidationException(result.ToErrorDictionary());
    }

    private static string ToCamelCase(string name)
    {
        // "Request.ToAmount" -> "toAmount": report the leaf property the client sent.
        var leaf = name[(name.LastIndexOf('.') + 1)..];
        return string.IsNullOrEmpty(leaf) ? leaf : char.ToLowerInvariant(leaf[0]) + leaf[1..];
    }
}
