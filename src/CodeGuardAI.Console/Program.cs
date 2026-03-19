using CodeGuardAI.Agents;
using CodeGuardAI.Core.Interfaces;
using CodeGuardAI.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text;

namespace CodeGuardAI.Console;

class Program
{
    static async Task Main(string[] args)
    {
        System.Console.OutputEncoding = Encoding.UTF8;
        
        System.Console.WriteLine(@"
╔══════════════════════════════════════════════════════════════╗
║                     CodeGuard AI                             ║
║            Multi-Agent Code Review System                    ║
╚══════════════════════════════════════════════════════════════╝
");

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddEnvironmentVariables();

#if DEBUG
        configuration.AddUserSecrets<Program>();
#endif

        var config = configuration.Build();

        var services = new ServiceCollection();
        ConfigureServices(services, config);
        var serviceProvider = services.BuildServiceProvider();

        try
        {
            // Initialize knowledge base
            System.Console.WriteLine("🔄 Initializing knowledge base...");
            var knowledgeBaseService = serviceProvider.GetRequiredService<IKnowledgeBaseService>();
            await knowledgeBaseService.InitializeAsync();
            System.Console.WriteLine("✅ Knowledge base initialized");

            // Get directory path from args or prompt user
            string directoryPath;
            if (args.Length > 0)
            {
                directoryPath = args[0];
            }
            else
            {
                System.Console.Write("\nCurrent Path: " + Directory.GetCurrentDirectory());
                System.Console.Write("\nEnter the directory path to review (or press Enter for 'sample-code'): ");
                var input = System.Console.ReadLine()?.Trim();
                directoryPath = string.IsNullOrWhiteSpace(input) 
                ? Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "../../../../../sample-code"))
                : input;                                    
            }

            if (!Directory.Exists(directoryPath))
            {
                System.Console.WriteLine($"❌ Directory not found: {directoryPath}");
                return;
            }

            System.Console.WriteLine($"\n🔍 Reviewing directory: {directoryPath}");
            System.Console.WriteLine("⏳ This may take a few moments...\n");

            // Run the review
            var orchestrator = serviceProvider.GetRequiredService<IReviewOrchestrator>();
            var results = await orchestrator.ReviewDirectoryAsync(directoryPath);

            // Display results
            DisplayResults(results);

            // Optionally save report
            System.Console.Write("\n💾 Save detailed report to file? (y/n): ");
            var saveReport = System.Console.ReadLine()?.Trim().ToLower();
            if (saveReport == "y" || saveReport == "yes")
            {
                var reportPath = SaveReport(results);
                System.Console.WriteLine($"✅ Report saved to: {reportPath}");
            }
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"\n❌ Error: {ex.Message}");
            System.Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }

        System.Console.WriteLine("\n✨ Review complete. Press any key to exit...");
        if (Environment.UserInteractive && !System.Console.IsInputRedirected)
        {
            System.Console.ReadKey();
        }
        else
        {
            System.Console.ReadLine(); // Fallback for debugging scenarios
        }
    }

    static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Configuration
        services.AddSingleton(configuration);

        // Logging
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // Infrastructure services
        services.AddSingleton<IAzureOpenAIService, AzureOpenAIService>();
        services.AddMcpServer().WithTools<McpFileSystemService>();
        services.AddSingleton<IMcpFileSystemService, McpFileSystemService>();
        services.AddSingleton<IKnowledgeBaseService>(sp =>
        {
            var openAI = sp.GetRequiredService<IAzureOpenAIService>();
            var logger = sp.GetRequiredService<ILogger<KnowledgeBaseService>>();
            var kbPath = configuration["KnowledgeBase:Path"] ?? "./knowledge-base";
            return new KnowledgeBaseService(openAI, logger, kbPath);
        });

        // Agents
        services.AddSingleton<ICodeReviewAgent, QualityReviewAgent>();
        services.AddSingleton<ICodeReviewAgent, SecurityReviewAgent>();

        // Orchestrator
        services.AddSingleton<IReviewOrchestrator, ReviewOrchestrator>();
    }

    static void DisplayResults(List<ReviewResult> results)
    {
        System.Console.WriteLine("\n" + new string('═', 80));
        System.Console.WriteLine("                           REVIEW RESULTS");
        System.Console.WriteLine(new string('═', 80) + "\n");

        foreach (var result in results)
        {
            var fileName = Path.GetFileName(result.FilePath);
            var status = result.TotalIssues == 0 ? "✅" : 
                        result.CriticalIssues > 0 ? "🔴" : "⚠️";

            System.Console.WriteLine($"{status} {fileName}");
            System.Console.WriteLine($"   Issues: {result.TotalIssues} ({result.CriticalIssues} critical)");
            System.Console.WriteLine($"   Duration: {result.ReviewDuration.TotalSeconds:F2}s");

            if (result.TotalIssues > 0)
            {
                System.Console.WriteLine($"   Quality: {result.QualityFindings.Count}, Security: {result.SecurityFindings.Count}");
                
                // Show top 3 critical issues
                var criticalIssues = result.QualityFindings
                    .Cast<Finding>()
                    .Concat(result.SecurityFindings)
                    .Where(f => f.Severity == Severity.Critical || f.Severity == Severity.High)
                    .Take(3)
                    .ToList();

                if (criticalIssues.Any())
                {
                    System.Console.WriteLine("   Top Issues:");
                    foreach (var issue in criticalIssues)
                    {
                        var severityIcon = issue.Severity == Severity.Critical ? "🔴" : "🟠";
                        System.Console.WriteLine($"      {severityIcon} Line {issue.LineNumber}: {issue.Title}");
                    }
                }
            }

            System.Console.WriteLine();
        }

        // Summary
        var totalFiles = results.Count;
        var totalIssues = results.Sum(r => r.TotalIssues);
        var criticalTotal = results.Sum(r => r.CriticalIssues);
        var qualityTotal = results.Sum(r => r.QualityFindings.Count);
        var securityTotal = results.Sum(r => r.SecurityFindings.Count);

        System.Console.WriteLine(new string('═', 80));
        System.Console.WriteLine("SUMMARY");
        System.Console.WriteLine(new string('═', 80));
        System.Console.WriteLine($"Files Reviewed:    {totalFiles}");
        System.Console.WriteLine($"Total Issues:      {totalIssues}");
        System.Console.WriteLine($"Critical Issues:   {criticalTotal}");
        System.Console.WriteLine($"Quality Issues:    {qualityTotal}");
        System.Console.WriteLine($"Security Issues:   {securityTotal}");
        System.Console.WriteLine(new string('═', 80));
    }

    static string SaveReport(List<ReviewResult> results)
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        
        // Get path to solution root reports folder
        var reportPath = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "../../../../../reports",
            $"review_{timestamp}.md"));
        
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);

        var sb = new StringBuilder();
        sb.AppendLine("# CodeGuard AI - Review Report");
        sb.AppendLine();
        sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();

        sb.AppendLine("## Summary");
        sb.AppendLine();
        sb.AppendLine($"- Files Reviewed: {results.Count}");
        sb.AppendLine($"- Total Issues: {results.Sum(r => r.TotalIssues)}");
        sb.AppendLine($"- Critical Issues: {results.Sum(r => r.CriticalIssues)}");
        sb.AppendLine($"- Quality Issues: {results.Sum(r => r.QualityFindings.Count)}");
        sb.AppendLine($"- Security Issues: {results.Sum(r => r.SecurityFindings.Count)}");
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();

        foreach (var result in results)
        {
            sb.AppendLine($"## {Path.GetFileName(result.FilePath)}");
            sb.AppendLine();
            sb.AppendLine($"**Path:** `{result.FilePath}`  ");  // Two spaces for line break
            sb.AppendLine($"**Issues:** {result.TotalIssues} ({result.CriticalIssues} critical)");
            sb.AppendLine();

            if (result.SecurityFindings.Any())
            {
                sb.AppendLine("### 🔒 Security Issues");
                sb.AppendLine();
                
                foreach (var finding in result.SecurityFindings.OrderByDescending(f => f.Severity))
                {
                    sb.AppendLine($"#### [{finding.Severity}] {finding.Title}");
                    sb.AppendLine();
                    sb.AppendLine($"**Line:** {finding.LineNumber}  ");  // Two spaces = line break
                    sb.AppendLine($"**Category:** {finding.Category}  ");
                    
                    if (!string.IsNullOrEmpty(finding.CweId))
                        sb.AppendLine($"**CWE:** {finding.CweId}  ");
                    
                    if (!string.IsNullOrEmpty(finding.OwaspCategory))
                        sb.AppendLine($"**OWASP:** {finding.OwaspCategory}  ");
                    
                    sb.AppendLine($"**Description:** {finding.Description}  ");
                    sb.AppendLine($"**Recommendation:** {finding.Recommendation}");
                    
                    if (finding.KnowledgeBaseReferences.Any())
                    {
                        sb.AppendLine($"**References:** {string.Join(", ", finding.KnowledgeBaseReferences)}");
                    }
                    
                    sb.AppendLine();  // Blank line between findings
                }
            }

            if (result.QualityFindings.Any())
            {
                sb.AppendLine("### ✨ Quality Issues");
                sb.AppendLine();
                
                foreach (var finding in result.QualityFindings.OrderByDescending(f => f.Severity))
                {
                    sb.AppendLine($"#### [{finding.Severity}] {finding.Title}");
                    sb.AppendLine();
                    sb.AppendLine($"**Line:** {finding.LineNumber}  ");  // Two spaces = line break
                    sb.AppendLine($"**Category:** {finding.Category}  ");
                    sb.AppendLine($"**Description:** {finding.Description}  ");
                    sb.AppendLine($"**Recommendation:** {finding.Recommendation}");
                    
                    if (finding.KnowledgeBaseReferences.Any())
                    {
                        sb.AppendLine($"**References:** {string.Join(", ", finding.KnowledgeBaseReferences)}");
                    }
                    
                    sb.AppendLine();  // Blank line between findings
                }
            }

            sb.AppendLine("---");
            sb.AppendLine();
        }

        File.WriteAllText(reportPath, sb.ToString());
        return reportPath;
    }
}