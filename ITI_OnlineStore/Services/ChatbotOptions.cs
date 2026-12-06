namespace FinalProject.Services
{
    // Bound to the "Anthropic" configuration section.
    // ApiKey is NOT stored in appsettings.json: set it with user-secrets or the
    // environment variable Anthropic__ApiKey.
    public class ChatbotOptions
    {
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "claude-haiku-5-5";
        public string BaseUrl { get; set; } = "https://api.anthropic.com/v1/messages";
        public int MaxTokens { get; set; } = 600;
    }
}