using System.ComponentModel.DataAnnotations;
using Wordition.Application.DTO.Texts;

namespace Wordition.Application.UseCases.Texts.Factory;

public static class FileExtensionValidation
{
    public static string GetExtension(TextRequest textRequest)
    {
        if (textRequest.File == null)
            return string.Empty;
        var extension = Path.GetExtension(textRequest.File.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(extension))
            return string.Empty;
        if (extension != ".txt" && extension != ".docx")
            throw new ValidationException();
        return extension;
    }
}