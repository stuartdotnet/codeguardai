public class KnowledgeBaseDocument
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Content { get; init; }
    public required string Category { get; init; }
    public List<string> Tags { get; init; } = new();
    public float[]? Embedding { get; set; }
}