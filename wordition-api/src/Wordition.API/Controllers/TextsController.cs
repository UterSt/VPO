using System.Security.Claims;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wordition.Application.DTO.Texts;
using Wordition.Application.Interfaces.Services;
using Wordition.Application.UseCases.Texts.Commands;
using Wordition.Application.UseCases.Texts.Queries;

namespace Wordition.API.Controllers;

[ApiVersion(1)]
[ApiController]
[Authorize]
[Route("api/v{version:apiVersion}/[controller]")]
public class TextsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TextsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("all")]
    public async Task<IActionResult> GetAll()
    {
        //var texts = await _textService.GetAllTextAsync(GetUserId());
        var texts = await _mediator.Send(new GetAllTextQuery(GetUserId()));
        return Ok(texts);
    }

    [HttpGet("{textId}")]
    public async Task<IActionResult> GetTokenText(Guid textId)
    {
        //var tokenizerText = await _textService.GetTextAsync(GetUserId(), textId);
        var tokenizerText = await _mediator.Send(new GetTextQuery(GetUserId(), textId));
        return Ok(tokenizerText);
    }

    [HttpPost]
    public async Task<IActionResult> AddText(TextRequest request)
    {
        //var response = await _textService.AddTextAsync(request,  GetUserId());
        var response = await _mediator.Send(new AddTextCommand(request, GetUserId()));
        return CreatedAtAction(nameof(GetTokenText), new { textId = response.Id }, response);
    }

    [HttpPut("{textId}")]
    public async Task<IActionResult> UpdateText(Guid textId, TextRequest request)
    {
        //await _textService.UpdateTextAsync( request, GetUserId(), textId);
        await _mediator.Send(new UpdateTextCommand(request, GetUserId(), textId));
        return Ok();
    }

    [HttpDelete("{textId}")]
    public async Task<IActionResult> DeleteTextAsync(Guid textId)
    {
        //await _textService.DeleteTextAsync(GetUserId(), textId);
        await _mediator.Send(new DeleteTextCommand(GetUserId(), textId));
        return Ok();
    }

    private Guid GetUserId()
    {
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        return userId;
    }
}