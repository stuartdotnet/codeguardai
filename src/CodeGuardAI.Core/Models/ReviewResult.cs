using CodeGuardAI.Core.Models;
public class ReviewResult
{
    public required string FilePath { get; init; }
    public List<QualityFinding> QualityFindings { get; init; } = new();
    public List<SecurityFinding> SecurityFindings { get; init; } = new();
    public DateTime ReviewedAt { get; init; } = DateTime.UtcNow;
    public TimeSpan ReviewDuration { get; init; }
    
    public int TotalIssues => QualityFindings.Count + SecurityFindings.Count;
    public int CriticalIssues => 
        QualityFindings.Count(f => f.Severity == Severity.Critical) +
        SecurityFindings.Count(f => f.Severity == Severity.Critical);
}
