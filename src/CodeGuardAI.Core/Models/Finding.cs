public abstract class Finding
{
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required Severity Severity { get; init; }
    public required int LineNumber { get; init; }
    public string? CodeSnippet { get; init; }
    public required string Recommendation { get; init; }
    public List<string> KnowledgeBaseReferences { get; init; } = new();
}
