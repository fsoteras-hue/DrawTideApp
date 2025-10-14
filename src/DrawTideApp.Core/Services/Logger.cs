namespace DrawTideApp.Core.Services;

/// <summary>
/// Interface for logging operations
/// </summary>
public interface IDrawTideLogger
{
    void LogDebug(string message);
    void LogInfo(string message);
    void LogWarning(string message);
    void LogError(string message, Exception? exception = null);
}

/// <summary>
/// Simple console logger implementation
/// </summary>
public class ConsoleLogger : IDrawTideLogger
{
    public void LogDebug(string message) => Console.WriteLine($"[DEBUG] {DateTime.Now:HH:mm:ss} {message}");
    public void LogInfo(string message) => Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss} {message}");
    public void LogWarning(string message) => Console.WriteLine($"[WARN] {DateTime.Now:HH:mm:ss} {message}");
    public void LogError(string message, Exception? exception = null)
    {
        Console.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss} {message}");
        if (exception != null)
        {
            Console.WriteLine($"  Exception: {exception.Message}");
        }
    }
}
