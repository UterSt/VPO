using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Wordition.Domain.Enums;

namespace Wordition.Application.DTO.Texts;

public class TextRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public required string Title { get; set; }
    [MaxLength(1000000)]
    public string Text { get; set; } = string.Empty;
    public IFormFile? File { get; set; }
    public bool IsPublic { get; set; }
    public Language Language { get; set; }
}