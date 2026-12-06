using FinalProject.Services;
using FinalProject.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FinalProject.Controllers
{
    public class ChatController : Controller
    {
        private const int MaxMessageLength = 500;
        private const int MaxHistoryTurns = 6;
        private const int MaxHistoryContentLength = 1000;

        private readonly IChatbotService _chatbot;

        public ChatController(IChatbotService chatbot)
        {
            _chatbot = chatbot;
        }

        // POST: /Chat/Send   (JSON body, anti-forgery token in the "RequestVerificationToken" header)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("chat")]
        public async Task<IActionResult> Send([FromBody] ChatRequest? request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
                return BadRequest(new { error = "Please type a message." });

            var message = request.Message.Trim();
            if (message.Length > MaxMessageLength)
                return BadRequest(new { error = $"Please keep your message under {MaxMessageLength} characters." });

            // Never trust the browser: limit and sanitise the history it sends back.
            var history = (request.History ?? new List<ChatTurn>())
                .Where(t => t != null && !string.IsNullOrWhiteSpace(t.Content))
                .TakeLast(MaxHistoryTurns)
                .Select(t => new ChatTurn
                {
                    Role = t.Role == "assistant" ? "assistant" : "user",
                    Content = t.Content.Length > MaxHistoryContentLength
                        ? t.Content[..MaxHistoryContentLength]
                        : t.Content
                })
                .ToList();

            var result = await _chatbot.AskAsync(message, history, cancellationToken);

            foreach (var product in result.Products)
                product.Url = Url.Action("Details", "Products", new { id = product.Id }) ?? string.Empty;

            return Json(result);
        }
    }
}