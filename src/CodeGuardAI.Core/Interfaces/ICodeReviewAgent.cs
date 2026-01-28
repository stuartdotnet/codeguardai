using CodeGuardAI.Core.Models;

namespace CodeGuardAI.Core.Interfaces;

public interface ICodeReviewAgent
{
    string AgentName { get; }
    Task<List<Finding>> ReviewAsync(CodeFile codeFile, CancellationToken cancellationToken = default);
}
