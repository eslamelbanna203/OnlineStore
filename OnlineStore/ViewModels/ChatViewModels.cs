namespace FinalProject.ViewModels
{
    // One previous message sent back by the browser (role = "user" or "assistant").
    public class ChatTurn
    {
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public List<ChatTurn> History { get; set; } = new();
    }

    // A product shown under the assistant's answer.
    public class ChatProductCard
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int AvailableQuantity { get; set; }
        public string Url { get; set; } = string.Empty;
    }

    public class ChatResponse
    {
        public string Reply { get; set; } = string.Empty;
        public List<ChatProductCard> Products { get; set; } = new();
    }
}