using System;

public static class LoggerHelper
{
    /// <summary>
    /// Logs a message to the console only in DEBUG mode.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Log(string message)
    {
#if DEBUG
        Console.WriteLine(message);
#endif
    }
}
