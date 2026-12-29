using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Rag.Api.Errors;

/// <summary>Turns every exception into the standard "problem details" format.</summary>
internal sealed class ApiExceptionHandler(IProblemDetailsService problems, ILogger<ApiExceptionHandler> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception error, CancellationToken cancel)
    {
        // The caller has gone, so nobody is left to answer.
        if (http.RequestAborted.IsCancellationRequested)
            return true;

        var problem = error switch
        {
            ApiException known => known,
            BadHttpRequestException bad => new ApiException(bad.StatusCode, "The request can't be read. It must be JSON with the fields of the API description."),
            _ => ApiException.Failed,
        };
        // Only the type: the message of an exception can contain a question, a row or an address.
        if (problem == ApiException.Failed && error != problem)
            log.LogError("Request failed: {ErrorType}", error.GetType().Name);

        http.Response.StatusCode = problem.Status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails { Status = problem.Status, Title = problem.Message },
        });
    }
}
