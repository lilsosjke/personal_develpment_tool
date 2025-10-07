namespace Application.Common;

public sealed class CreatedResponse
{
    public Guid Id { get; set; }
    public string Message { get; set; } = string.Empty;

    public CreatedResponse(Guid id, string message = "Resource created successfully")
    {
        Id = id;
        Message = message;
    }
}