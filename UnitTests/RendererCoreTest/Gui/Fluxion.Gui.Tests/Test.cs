// SPDX-License-Identifier: BSD-2-Clause
using System.Runtime.CompilerServices;

namespace Fluxion.Gui.Tests;

/// <summary>The checks of the tests: each failure is printed with the check and where it is, and counted.</summary>
internal static class Test
{
    public static int Checks { get; private set; }
    public static int Failures { get; private set; }

    public static void Bool(bool condition, [CallerArgumentExpression(nameof(condition))] string expression = "",
                            [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => Check(condition, expression, file, line);

    public static void Int(long actual, long expected, [CallerArgumentExpression(nameof(actual))] string expression = "",
                           [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => Check(actual == expected, $"{expression} is {actual}, not {expected}", file, line);

    public static void Float(double actual, double expected, double epsilon, [CallerArgumentExpression(nameof(actual))] string expression = "",
                             [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => Check(double.Abs(actual - expected) <= epsilon, $"{expression} is {actual}, not {expected} (within {epsilon})", file, line);

    public static void String(string? actual, string? expected, [CallerArgumentExpression(nameof(actual))] string expression = "",
                              [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => Check(actual == expected, $"{expression} is \"{actual}\", not \"{expected}\"", file, line);

    /// <summary>A time or a count measured on the way, printed, never failed.</summary>
    public static void Duration(string measured) => Console.WriteLine($"  {measured}");

    public static void Fail(string message, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => Check(false, message, file, line);

    private static void Check(bool condition, string what, string file, int line)
    {
        Checks++;
        if (condition)
            return;
        Failures++;
        Console.WriteLine($"  {Path.GetFileName(file)}:{line}: {what}");
    }
}
