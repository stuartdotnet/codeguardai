public interface IReviewOrchestrator
{
    Task<List<ReviewResult>> ReviewDirectoryAsync(string directoryPath, CancellationToken cancellationToken = default);
    Task<ReviewResult> ReviewFileAsync(string filePath, CancellationToken cancellationToken = default);
}
