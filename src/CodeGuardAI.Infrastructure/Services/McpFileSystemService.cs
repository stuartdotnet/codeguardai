using CodeGuardAI.Core.Models;
using Microsoft.Extensions.Logging;

public class McpFileSystemService : IMcpFileSystemService
{
    private readonly ILogger<McpFileSystemService> _logger;

    public McpFileSystemService(ILogger<McpFileSystemService> logger)
    {
        _logger = logger;
    }

    public async Task<List<CodeFile>> ReadDirectoryAsync(string directoryPath, string searchPattern = "*.cs", CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(directoryPath))
        {
            throw new DirectoryNotFoundException($"Directory not found: {directoryPath}");
        }

        var codeFiles = new List<CodeFile>();
        var files = Directory.GetFiles(directoryPath, searchPattern, SearchOption.AllDirectories);

        _logger.LogInformation("Found {FileCount} files matching pattern {Pattern}", files.Length, searchPattern);

        foreach (var filePath in files)
        {
            try
            {
                var codeFile = await ReadFileAsync(filePath, cancellationToken);
                codeFiles.Add(codeFile);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read file: {FilePath}", filePath);
            }
        }

        return codeFiles;
    }

    public async Task<CodeFile> ReadFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        var fileInfo = new FileInfo(filePath);
        var content = await File.ReadAllTextAsync(filePath, cancellationToken);

        return new CodeFile
        {
            FilePath = filePath,
            Content = content,
            Language = GetLanguageFromExtension(fileInfo.Extension),
            SizeInBytes = fileInfo.Length,
            LastModified = fileInfo.LastWriteTimeUtc
        };
    }

    private static string GetLanguageFromExtension(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".cs" => "csharp",
            ".js" => "javascript",
            ".ts" => "typescript",
            ".py" => "python",
            ".java" => "java",
            _ => "unknown"
        };
    }
}
