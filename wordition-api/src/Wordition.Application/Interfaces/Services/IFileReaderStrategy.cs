namespace Wordition.Application.Interfaces.Services;

public interface IFileReaderStrategy
{
    public Task<string> ReadFile(Stream stream, CancellationToken cancellationToken);
}