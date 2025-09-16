namespace TruYum.Models
{
    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public string? ConversationId { get; set; }
    }

    public class ChatResponse
    {
        public string Reply { get; set; } = string.Empty;
        public string? ConversationId { get; set; }
    }
}

