using CodeGuardAI.Core.Interfaces;
using CodeGuardAI.Core.Models;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

public class ReviewOrchestrator : IReviewOrchestrator
{
    private readonly IMcpFileSystemService _fileSystemService;
    private readonly IEnumerable<ICodeReviewAgent> _agents;
    private readonly ILogger<ReviewOrchestrator> _logger;

    public ReviewOrchestrator(
        IMcpFileSystemService fileSystemService,
        IEnumerable<ICodeReviewAgent> agents,
        ILogger<ReviewOrchestrator> logger)
    {
        _fileSystemService = fileSystemService;
        _agents = agents;
        _logger = logger;
    }

    public async Task<List<ReviewResult>> ReviewDirectoryAsync(string directoryPath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting directory review: {DirectoryPath}", directoryPath);

        var codeFiles = await _fileSystemService.ReadDirectoryAsync(directoryPath, "*.cs", cancellationToken);
        
        _logger.LogInformation("Found {FileCount} C# files to review", codeFiles.Count);

        var results = new List<ReviewResult>();

        foreach (var codeFile in codeFiles)
        {
            var result = await ReviewFileAsync(codeFile.FilePath, cancellationToken);
            results.Add(result);
        }

        _logger.LogInformation("Directory review completed. Reviewed {Count} files", results.Count);
        LogSummary(results);

        return results;
    }

    public async Task<ReviewResult> ReviewFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting file review: {FilePath}", filePath);
        
        var stopwatch = Stopwatch.StartNew();
        var codeFile = await _fileSystemService.ReadFileAsync(filePath, cancellationToken);

        var qualityFindings = new List<QualityFinding>();
        var securityFindings = new List<SecurityFinding>();

        // Run agents in parallel
        var agentTasks = _agents.Select(async agent =>
        {
            _logger.LogInformation("{AgentName} reviewing {FilePath}", agent.AgentName, filePath);
            var findings = await agent.ReviewAsync(codeFile, cancellationToken);
            _logger.LogInformation("{AgentName} found {Count} issues", agent.AgentName, findings.Count);
            return (Agent: agent, Findings: findings);
        });

        var agentResults = await Task.WhenAll(agentTasks);

        // Categorize findings by agent type
        foreach (var (agent, findings) in agentResults)
        {
            foreach (var finding in findings)
            {
                if (finding is QualityFinding qf)
                {
                    qualityFindings.Add(qf);
                }
                else if (finding is SecurityFinding sf)
                {
                    securityFindings.Add(sf);
                }
            }
        }

        stopwatch.Stop();

        var result = new ReviewResult
        {
            FilePath = filePath,
            QualityFindings = qualityFindings,
            SecurityFindings = securityFindings,
            ReviewDuration = stopwatch.Elapsed
        };

        _logger.LogInformation(
            "File review completed: {FilePath} - {TotalIssues} issues ({CriticalIssues} critical) in {Duration}ms",
            filePath,
            result.TotalIssues,
            result.CriticalIssues,
            stopwatch.ElapsedMilliseconds);

        return result;
    }

    private void LogSummary(List<ReviewResult> results)
    {
        var totalIssues = results.Sum(r => r.TotalIssues);
        var criticalIssues = results.Sum(r => r.CriticalIssues);
        var totalQuality = results.Sum(r => r.QualityFindings.Count);
        var totalSecurity = results.Sum(r => r.SecurityFindings.Count);

        _logger.LogInformation(@"
╔══════════════════════════════════════════════════════════════╗
║                    REVIEW SUMMARY                            ║
╠══════════════════════════════════════════════════════════════╣
║  Files Reviewed:        {0,-10}                         ║
║  Total Issues:          {1,-10}                         ║
║  Critical Issues:       {2,-10}                         ║
║  Quality Issues:        {3,-10}                         ║
║  Security Issues:       {4,-10}                         ║
╚══════════════════════════════════════════════════════════════╝",
            results.Count,
            totalIssues,
            criticalIssues,
            totalQuality,
            totalSecurity);
    }
}