using Wordition.Application.Interfaces.Services;

namespace Wordition.Application.UseCases.Texts.Factory;

public class TxtReaderStrategy : IFileReaderStrategy
{
    public async Task<string> ReadFile(Stream stream, CancellationToken cancellationToken)
    {
        var reader = new StreamReader(stream);
        var text = await reader.ReadToEndAsync(cancellationToken);
        return text;
    }
}