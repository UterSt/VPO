using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wordition.Application.DTO;
using Wordition.Application.DTO.Translations;
using Wordition.Application.Interfaces.Services;

namespace Wordition.API.Controllers;

[ApiVersion(1)]
[Authorize]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
public class TranslationController : ControllerBase
{
    private ITranslatorService _translatorService;

    public TranslationController(ITranslatorService translatorService)
    {
        _translatorService = translatorService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTranslation([FromQuery] TranslationRequest request)
    {
        var result = await _translatorService.GetTranslationAsync(request);
        return Ok(result);
    }
}