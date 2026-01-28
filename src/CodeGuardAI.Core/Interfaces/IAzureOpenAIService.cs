public interface IAzureOpenAIService
{
    Task<string> GetCompletionAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default);
    Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default);
}