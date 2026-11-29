namespace TaskFlow.Web.Services;

public class ApiException(int statusCode, ApiProblem problem)
    : Exception(problem.Detail ?? problem.Title ?? $"HTTP {statusCode}")
{
    public int StatusCode { get; } = statusCode;
    public ApiProblem Problem { get; } = problem;
}
