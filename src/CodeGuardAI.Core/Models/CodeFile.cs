namespace CodeGuardAI.Core.Models;

public class CodeFile
{
    public required string FilePath { get; init; }
    public required string Content { get; init; }
    public string Language { get; init; } = "csharp";
    public long SizeInBytes { get; init; }
    public DateTime LastModified { get; init; }
}
