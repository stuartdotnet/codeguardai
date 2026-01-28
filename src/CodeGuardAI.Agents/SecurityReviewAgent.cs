// QualityReviewAgent.cs
namespace CodeGuardAI.Agents;

using CodeGuardAI.Core.Interfaces;
using CodeGuardAI.Core.Models;
using Microsoft.Extensions.Logging;
using System.Text.Json;

public class SecurityReviewAgent : ICodeReviewAgent
{
    private readonly IAzureOpenAIService _openAIService;
    private readonly IKnowledgeBaseService _knowledgeBaseService;
    private readonly ILogger<SecurityReviewAgent> _logger;

    public string AgentName => "Security Review Agent";

    public SecurityReviewAgent(
        IAzureOpenAIService openAIService,
        IKnowledgeBaseService knowledgeBaseService,
        ILogger<SecurityReviewAgent> logger)
    {
        _openAIService = openAIService;
        _knowledgeBaseService = knowledgeBaseService;
        _logger = logger;
    }

    public async Task<List<Finding>> ReviewAsync(CodeFile codeFile, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Security review starting for: {FilePath}", codeFile.FilePath);

        // Retrieve relevant security knowledge
        var knowledgeDocs = await _knowledgeBaseService.SearchAsync(
            $"security vulnerabilities OWASP injection authentication {Path.GetFileName(codeFile.FilePath)}",
            topResults: 3,
            cancellationToken);

        var knowledgeContext = string.Join("\n\n", knowledgeDocs.Select(d => 
            $"## {d.Title}\n{d.Content.Substring(0, Math.Min(d.Content.Length, 500))}..."));

        var systemPrompt = BuildSystemPrompt(knowledgeContext);
        var userPrompt = BuildUserPrompt(codeFile);

        var response = await _openAIService.GetCompletionAsync(systemPrompt, userPrompt, cancellationToken);
        
        var findings = ParseResponse(response, knowledgeDocs);
        
        _logger.LogInformation("Security review completed. Found {Count} issues", findings.Count);
        
        return findings;
    }

    private static string BuildSystemPrompt(string knowledgeContext)
    {
        return $@"You are an expert security reviewer specializing in identifying vulnerabilities in C# code.

    Your task is to review code for security issues including:
    - SQL injection vulnerabilities
    - Cross-site scripting (XSS)
    - Insecure authentication/authorization
    - Sensitive data exposure
    - Security misconfigurations
    - Known vulnerabilities in dependencies
    - Insufficient logging

    Reference the OWASP Top 10 and CWE classifications where applicable.

    Use the following knowledge base as reference:

    {knowledgeContext}

    CRITICAL: You MUST respond with ONLY a valid JSON array. Do not include any explanation, preamble, or markdown formatting.

    Each finding must have this EXACT structure:
    {{
        ""title"": ""Brief title"",
        ""description"": ""Detailed explanation"",
        ""severity"": ""Critical"",
        ""lineNumber"": 23,
        ""codeSnippet"": ""vulnerable code"",
        ""recommendation"": ""How to fix"",
        ""category"": ""Injection"",
        ""cweId"": ""CWE-89"",
        ""owaspCategory"": ""A03:2021"",
        ""knowledgeBaseReferences"": [""SQL Injection Prevention""]
    }}

    Valid severity values: Info, Low, Medium, High, Critical
    Valid category values: Injection, AuthenticationAuthorizarion, SensitiveDataExposure, XmlExternalEntities, BrokenAccessControl, SecurityMisconfiguration, CrossSiteScripting, InsecureDeserialization, KnownVulnerabilities, InsufficientLogging

    If no issues found, return exactly: []";
    }

    private static string BuildUserPrompt(CodeFile codeFile)
    {
        return $@"Review this C# code file for security vulnerabilities:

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
                _logger.LogInformation("No security issues found by agent");
                return findings;
            }
            
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true
            };
            
            var jsonFindings = JsonSerializer.Deserialize<List<SecurityFindingDto>>(json, options);
            
            if (jsonFindings != null)
            {
                foreach (var dto in jsonFindings)
                {
                    // Validate that required fields are populated
                    if (string.IsNullOrEmpty(dto.Title) || string.IsNullOrEmpty(dto.Description))
                    {
                        _logger.LogWarning("Skipping security finding with missing title or description");
                        continue;
                    }
                    
                    findings.Add(new SecurityFinding
                    {
                        Title = dto.Title,
                        Description = dto.Description,
                        Severity = Enum.TryParse<Severity>(dto.Severity, true, out var severity) ? severity : Severity.Medium,
                        LineNumber = dto.LineNumber,
                        CodeSnippet = dto.CodeSnippet,
                        Recommendation = dto.Recommendation ?? "No recommendation provided",
                        Category = Enum.TryParse<SecurityCategory>(dto.Category, true, out var category) ? category : SecurityCategory.SecurityMisconfiguration,
                        CweId = dto.CweId,
                        OwaspCategory = dto.OwaspCategory,
                        KnowledgeBaseReferences = dto.KnowledgeBaseReferences ?? new List<string>()
                    });
                }
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse security review response as JSON. Response: {Response}", response);
            
            // Try to extract any meaningful information from the text
            _logger.LogWarning("Attempting to parse response as plain text");
            findings.Add(new SecurityFinding
            {
                Title = "Parsing Error",
                Description = $"Failed to parse LLM response. Raw response: {response.Substring(0, Math.Min(500, response.Length))}",
                Severity = Severity.Info,
                LineNumber = 0,
                Recommendation = "Check LLM response format",
                Category = SecurityCategory.SecurityMisconfiguration,
                KnowledgeBaseReferences = new List<string>()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error parsing security review response. Response: {Response}", response);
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

    private class SecurityFindingDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Severity { get; set; } = "Medium";
        public int LineNumber { get; set; }
        public string? CodeSnippet { get; set; }
        public string Recommendation { get; set; } = string.Empty;
        public string Category { get; set; } = "SecurityMisconfiguration";
        public string? CweId { get; set; }
        public string? OwaspCategory { get; set; }
        public List<string> KnowledgeBaseReferences { get; set; } = new();
    }
}