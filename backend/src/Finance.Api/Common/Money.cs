namespace Finance.Api.Common;

public static class Money
{
    /// <summary>Largest absolute value that fits NUMERIC(18, 2).</summary>
    public const decimal Max = 9_999_999_999_999_999.99m;

    /// <summary>Fits NUMERIC(18, 2): at most two decimal places and within range.</summary>
    public static bool IsValid(decimal value) => Math.Abs(value) <= Max && decimal.Round(value, 2) == value;

    public static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
