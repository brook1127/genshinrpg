namespace App.CLI;

public class CommandResult
{
    public bool Success { get; }
    public string Message { get; }
    public object? Data { get; }

    public CommandResult(bool success, string message, object? data = null)
    {
        Success = success;
        Message = message;
        Data = data;
    }

    public static CommandResult Ok(string message = "", object? data = null) => new(true, message, data);
    public static CommandResult Fail(string error, object? data = null) => new(false, error, data);
}
