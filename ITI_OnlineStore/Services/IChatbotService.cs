using FinalProject.ViewModels;

namespace FinalProject.Services
{
    public interface IChatbotService
    {
        Task<ChatResponse> AskAsync(string message, IReadOnlyList<ChatTurn> history, CancellationToken cancellationToken = default);
    }
}