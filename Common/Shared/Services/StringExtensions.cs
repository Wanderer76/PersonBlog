namespace System;

public static class StringExtensions
{
    public static bool IsNullOrWhiteSpace(this string? value) => string.IsNullOrWhiteSpace(value);
    public static bool IsNullOrEmpty(this string? value) => string.IsNullOrEmpty(value);

    /// <summary>
    /// Если в строке есть символы вернет Trimmed иначе null
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    public static string? GetNullOrTrimmed(this string? value)
    {
        if(value == null) return null;
        if(value.IsNullOrWhiteSpace()) return null;
        return value.Trim();
    }
}
