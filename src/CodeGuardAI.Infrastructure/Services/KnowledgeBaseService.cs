using Microsoft.Extensions.Logging;

public class KnowledgeBaseService : IKnowledgeBaseService
{
    private readonly IAzureOpenAIService _openAIService;
    private readonly ILogger<KnowledgeBaseService> _logger;
    private readonly string _knowledgeBasePath;
    private List<KnowledgeBaseDocument> _documents = new();
    private bool _isInitialized;

public KnowledgeBaseService(
    IAzureOpenAIService openAIService, 
    ILogger<KnowledgeBaseService> logger,
    string knowledgeBasePath = "./knowledge-base")
    {
        _openAIService = openAIService;
        _logger = logger;
        
        // If relative path, make it relative to the app's base directory
        if (!Path.IsPathRooted(knowledgeBasePath))
        {
            _knowledgeBasePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, knowledgeBasePath);
        }
        else
        {
            _knowledgeBasePath = knowledgeBasePath;
        }
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
         if (_isInitialized)
        {
            _logger.LogInformation("Knowledge base already initialized");
            return;
        }

        _logger.LogInformation("Initializing knowledge base from {Path}", _knowledgeBasePath);

        if (!Directory.Exists(_knowledgeBasePath))
        {
            _logger.LogWarning("Knowledge base directory not found: {Path}", _knowledgeBasePath);
            _logger.LogWarning("Current directory: {CurrentDir}", Directory.GetCurrentDirectory());
            _logger.LogWarning("Base directory: {BaseDir}", AppDomain.CurrentDomain.BaseDirectory);
            _isInitialized = true;
            return;
        }

        var markdownFiles = Directory.GetFiles(_knowledgeBasePath, "*.md", SearchOption.AllDirectories);
        _logger.LogInformation("Found {Count} markdown files", markdownFiles.Length);

        foreach (var filePath in markdownFiles)
        {
            try
            {
                var content = await File.ReadAllTextAsync(filePath, cancellationToken);
                var relativePath = Path.GetRelativePath(_knowledgeBasePath, filePath);
                var category = Path.GetDirectoryName(relativePath) ?? "general";
                
                var document = new KnowledgeBaseDocument
                {
                    Id = Guid.NewGuid().ToString(),
                    Title = Path.GetFileNameWithoutExtension(filePath),
                    Content = content,
                    Category = category,
                    Tags = ExtractTags(content)
                };

                // Generate embedding
                document.Embedding = await _openAIService.GetEmbeddingAsync(content, cancellationToken);
                
                _documents.Add(document);
                _logger.LogDebug("Indexed document: {Title}", document.Title);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process file: {FilePath}", filePath);
            }
        }

        _isInitialized = true;
        _logger.LogInformation("Knowledge base initialized with {Count} documents", _documents.Count);
    }

    public async Task<List<KnowledgeBaseDocument>> SearchAsync(string query, int topResults = 5, CancellationToken cancellationToken = default)
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("Knowledge base not initialized. Call InitializeAsync first.");
        }

        if (_documents.Count == 0)
        {
            return new List<KnowledgeBaseDocument>();
        }

        var queryEmbedding = await _openAIService.GetEmbeddingAsync(query, cancellationToken);
        
        var scoredDocuments = _documents
            .Select(doc => new
            {
                Document = doc,
                Score = CosineSimilarity(queryEmbedding, doc.Embedding!)
            })
            .OrderByDescending(x => x.Score)
            .Take(topResults)
            .Select(x => x.Document)
            .ToList();

        return scoredDocuments;
    }

    public Task IndexDocumentAsync(KnowledgeBaseDocument document, CancellationToken cancellationToken = default)
    {
        _documents.Add(document);
        return Task.CompletedTask;
    }

    public Task<bool> IsInitializedAsync()
    {
        return Task.FromResult(_isInitialized);
    }

    private static List<string> ExtractTags(string content)
    {
        var tags = new List<string>();
        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        
        foreach (var line in lines.Take(10))
        {
            if (line.StartsWith("Tags:", StringComparison.OrdinalIgnoreCase))
            {
                var tagLine = line.Substring(5).Trim();
                tags.AddRange(tagLine.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => t.Trim()));
                break;
            }
        }
        
        return tags;
    }

    private static float CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length)
        {
            throw new ArgumentException("Vectors must have the same length");
        }

        float dotProduct = 0;
        float magnitudeA = 0;
        float magnitudeB = 0;

        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
            magnitudeA += a[i] * a[i];
            magnitudeB += b[i] * b[i];
        }

        magnitudeA = (float)Math.Sqrt(magnitudeA);
        magnitudeB = (float)Math.Sqrt(magnitudeB);

        if (magnitudeA == 0 || magnitudeB == 0)
        {
            return 0;
        }

        return dotProduct / (magnitudeA * magnitudeB);
    }
}