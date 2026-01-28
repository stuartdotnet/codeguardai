namespace CodeGuardAI.Core.Models;

public class SecurityFinding : Finding
{
    public SecurityCategory Category { get; init; }
    public string? CweId { get; init; }
    public string? OwaspCategory { get; init; }
}
