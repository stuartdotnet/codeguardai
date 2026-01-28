using CodeGuardAI.Core.Interfaces;
using CodeGuardAI.Core.Models;
using Microsoft.Extensions.Logging;
using System.Text.Json;

public class QualityReviewAgent : ICodeReviewAgent
{
    private readonly IAzureOpenAIService _openAIService;
    private readonly IKnowledgeBaseService _knowledgeBaseService;
    private readonly ILogger<QualityReviewAgent> _logger;

    public string AgentName => "Quality Review Agent";

    public QualityReviewAgent(
        IAzureOpenAIService openAIService,
        IKnowledgeBaseService knowledgeBaseService,
        ILogger<QualityReviewAgent> logger)
    {
        _openAIService = openAIService;
        _knowledgeBaseService = knowledgeBaseService;
        _logger = logger;
    }

    public async Task<List<Finding>> ReviewAsync(CodeFile codeFile, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Quality review starting for: {FilePath}", codeFile.FilePath);

        // Retrieve relevant knowledge base documents
        var knowledgeDocs = await _knowledgeBaseService.SearchAsync(
            $"code quality clean code SOLID principles code smells {Path.GetFileName(codeFile.FilePath)}",
            topResults: 3,
            cancellationToken);

        var knowledgeContext = string.Join("\n\n", knowledgeDocs.Select(d => 
            $"## {d.Title}\n{d.Content.Substring(0, Math.Min(d.Content.Length, 50))}..."));

        var systemPrompt = BuildSystemPrompt(knowledgeContext);
        var userPrompt = BuildUserPrompt(codeFile);

        var response = await _openAIService.GetCompletionAsync(systemPrompt, userPrompt, cancellationToken);
        
        var findings = ParseResponse(response, knowledgeDocs);
        
        _logger.LogInformation("Quality review completed. Found {Count} issues", findings.Count);
        
        return findings;
    }

    private static string BuildSystemPrompt(string knowledgeContext)
    {
        return $@"You are a senior code quality reviewer with expertise in clean code, SOLID principles, and software design patterns.

    IMPORTANT: Do NOT report security vulnerabilities like SQL injection, XSS, or authentication issues. 
    Focus ONLY on code quality, maintainability, and design patterns. Security issues are handled by a separate security agent.

    Your task is to review C# code and identify quality issues including:
    - Code smells and anti-patterns (God classes, long methods, duplicated code)
    - Violations of SOLID principles
    - Poor naming conventions
    - Lack of testability (hard to test code, tight coupling)
    - Performance concerns (inefficient algorithms, N+1 queries)
    - Maintainability issues (complex logic, deep nesting, magic numbers)
    - Missing or poor documentation

    Use the following knowledge base as reference for your review:

    {knowledgeContext}

    CRITICAL: You MUST respond with ONLY a valid JSON array. Do not include any explanation, preamble, or markdown formatting.

    Each finding in the array must have this EXACT structure:
    {{
        ""title"": ""Brief title of the issue"",
        ""description"": ""Detailed explanation of the problem"",
        ""severity"": ""Medium"",
        ""lineNumber"": 23,
        ""codeSnippet"": ""relevant code if applicable"",
        ""recommendation"": ""How to fix this issue"",
        ""category"": ""CodeSmell"",
        ""knowledgeBaseReferences"": [""Document title""]
    }}

    Valid severity values: Info, Low, Medium, High, Critical
    Valid category values: CodeSmell, DesignPattern, Maintainability, Performance, Testability, Documentation, NamingConvention

    If no issues found, return exactly: []

    Example valid response focusing on QUALITY not security:
    [
        {{
            ""title"": ""God Class - Too Many Responsibilities"",
            ""description"": ""The UserService class violates Single Responsibility Principle with multiple unrelated methods"",
            ""severity"": ""High"",
            ""lineNumber"": 15,
            ""codeSnippet"": ""public class UserService"",
            ""recommendation"": ""Split into UserRepository, EmailService, and ActivityLogger following SRP"",
            ""category"": ""DesignPattern"",
            ""knowledgeBaseReferences"": [""SOLID Principles""]
        }}
    ]";
    }


    private static string BuildUserPrompt(CodeFile codeFile)
    {
        return $@"Review this C# code file for quality issues:

        File: {codeFile.FilePath}
        Size: {codeFile.SizeInBytes} bytes

        ```csharp
        {codeFile.Content}
        ```

        Provide your findings as a JSON array.";
    }

    private List<Finding> ParseResponse(string response, List<KnowledgeBaseDocument> knowledgeDocs)
    {
        var findings = new List<Finding>();
        
        try
        {
            // Log the raw response for debugging
            _logger.LogDebug("Raw LLM Response: {Response}", response);
            
            // Extract JSON from response (handle markdown code blocks)
            var json = ExtractJson(response);
            
            _logger.LogDebug("Extracted JSON: {Json}", json);
            
            // Check if response is empty array
            if (json.Trim() == "[]")
            {
                _logger.LogInformation("No issues found by agent");
                return findings;
            }
            
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true
            };
            
            var jsonFindings = JsonSerializer.Deserialize<List<QualityFindingDto>>(json, options);
            
            if (jsonFindings != null)
            {
                foreach (var dto in jsonFindings)
                {
                    // Validate that required fields are populated
                    if (string.IsNullOrEmpty(dto.Title) || string.IsNullOrEmpty(dto.Description))
                    {
                        _logger.LogWarning("Skipping finding with missing title or description");
                        continue;
                    }
                    
                    findings.Add(new QualityFinding
                    {
                        Title = dto.Title,
                        Description = dto.Description,
                        Severity = Enum.TryParse<Severity>(dto.Severity, true, out var severity) ? severity : Severity.Medium,
                        LineNumber = dto.LineNumber,
                        CodeSnippet = dto.CodeSnippet,
                        Recommendation = dto.Recommendation ?? "No recommendation provided",
                        Category = Enum.TryParse<QualityCategory>(dto.Category, true, out var category) ? category : QualityCategory.CodeSmell,
                        KnowledgeBaseReferences = dto.KnowledgeBaseReferences ?? new List<string>()
                    });
                }
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse quality review response as JSON. Response: {Response}", response);
            
            // Try to extract any meaningful information from the text
            _logger.LogWarning("Attempting to parse response as plain text");
            findings.Add(new QualityFinding
            {
                Title = "Parsing Error",
                Description = $"Failed to parse LLM response. Raw response: {response.Substring(0, Math.Min(500, response.Length))}",
                Severity = Severity.Info,
                LineNumber = 0,
                Recommendation = "Check LLM response format",
                Category = QualityCategory.CodeSmell,
                KnowledgeBaseReferences = new List<string>()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error parsing quality review response. Response: {Response}", response);
        }
        
        return findings;
    }

    private static string ExtractJson(string response)
    {
        var trimmed = response.Trim();
        
        if (trimmed.StartsWith("```json"))
        {
            var start = trimmed.IndexOf('[');
            var end = trimmed.LastIndexOf(']');
            if (start >= 0 && end > start)
            {
                return trimmed.Substring(start, end - start + 1);
            }
        }
        
        if (trimmed.StartsWith('['))
        {
            return trimmed;
        }
        
        var jsonStart = trimmed.IndexOf('[');
        var jsonEnd = trimmed.LastIndexOf(']');
        if (jsonStart >= 0 && jsonEnd > jsonStart)
        {
            return trimmed.Substring(jsonStart, jsonEnd - jsonStart + 1);
        }
        
        return trimmed;
    }

    private class QualityFindingDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Severity { get; set; } = "Medium";
        public int LineNumber { get; set; }
        public string? CodeSnippet { get; set; }
        public string Recommendation { get; set; } = string.Empty;
        public string Category { get; set; } = "CodeSmell";
        public List<string> KnowledgeBaseReferences { get; set; } = new();
    }
}
