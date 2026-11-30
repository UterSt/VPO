using Wordition.Application.Interfaces.Services;

namespace Wordition.Application.UseCases.Texts.Factory;

public static class FileReaderFactory
{
    public static IFileReaderStrategy GetStrategy(string extension)
    {
        return extension switch
        {
            ".txt" => new TxtReaderStrategy(),
            ".docx" => new DocxReaderStrategy(),
            _ => throw new Exception()
        };
    }
}