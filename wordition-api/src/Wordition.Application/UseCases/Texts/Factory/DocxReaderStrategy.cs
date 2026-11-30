using Wordition.Application.Interfaces.Services;

namespace Wordition.Application.UseCases.Texts.Factory;

public class DocxReaderStrategy : IFileReaderStrategy
{
    public async Task<string> ReadFile(Stream stream, CancellationToken cancellationToken)
    {
        var text = "";
        return text;
    }
}