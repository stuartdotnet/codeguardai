public interface IKnowledgeBaseService
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<List<KnowledgeBaseDocument>> SearchAsync(string query, int topResults = 5, CancellationToken cancellationToken = default);
    Task IndexDocumentAsync(KnowledgeBaseDocument document, CancellationToken cancellationToken = default);
    Task<bool> IsInitializedAsync();
}
