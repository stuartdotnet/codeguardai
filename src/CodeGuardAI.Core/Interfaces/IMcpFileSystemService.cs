using CodeGuardAI.Core.Models;

public interface IMcpFileSystemService
{
    Task<List<CodeFile>> ReadDirectoryAsync(string directoryPath, string searchPattern = "*.cs", CancellationToken cancellationToken = default);
    Task<CodeFile> ReadFileAsync(string filePath, CancellationToken cancellationToken = default);
}
