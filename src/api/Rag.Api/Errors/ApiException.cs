namespace Rag.Api.Errors;

/// <summary>A problem that the caller can understand. The message is shown, so it never contains internal details.</summary>
internal sealed class ApiException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;

    public static ApiException UnknownUser { get; } = new(StatusCodes.Status404NotFound, "There is no user with this ID.");

    /// <summary>The same for a chat of someone else, so nobody learns that it exists.</summary>
    public static ApiException UnknownChat { get; } = new(StatusCodes.Status404NotFound, "There is no chat with this ID.");

    public static ApiException EmptyMessage { get; } = new(StatusCodes.Status400BadRequest, "The message is empty.");

    public static ApiException Busy { get; } = new(StatusCodes.Status409Conflict, "This chat is still replying. Wait for the answer, then ask again.");

    /// <summary>Azure or a database failed. The log says which kind of error it was.</summary>
    public static ApiException Failed { get; } = new(StatusCodes.Status502BadGateway, "The assistant can't answer at the moment. Please try again.");
}
