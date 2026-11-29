namespace TaskFlow.Web.Services;

// Клиентская модель ProblemDetails/ValidationProblemDetails
public class ApiProblem
{
    public string? Type { get; set; }
    public string? Title { get; set; }
    public int? Status { get; set; }
    public string? Detail { get; set; }

    // Ключ - имя свойства DTO ("Title", "DueDate"), значение - сообщения
    public Dictionary<string, string[]> Errors { get; set; } = [];
}
