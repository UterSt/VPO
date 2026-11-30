using System.Security.Claims;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wordition.Application.DTO.Decks;
using Wordition.Application.UseCases.Card.Queries;
using Wordition.Application.UseCases.Decks.Commands;
using Wordition.Application.UseCases.Decks.Queries;

namespace Wordition.API.Controllers;

[ApiVersion(1)]
[Authorize]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
public class DecksController : ControllerBase
{
    private readonly IMediator _mediator;

    public DecksController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{deckId}")]
    public async Task<IActionResult> GetDeck(Guid deckId)
    {
        var response = await _mediator.Send(new GetDeckQuery(GetUserId(), deckId));
        return Ok(response);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllDecks()
    {
        var response = await _mediator.Send(new GetAllDecksQuery(GetUserId()));
        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> AddDeck(DeckRequest deckRequest)
    {
        var response = await _mediator.Send(new AddDeckCommand(deckRequest, GetUserId()));
        return CreatedAtAction(nameof(GetDeck), new { deckId = response.Id }, response.Id);
    }

    [HttpDelete("{deckId}")]
    public async Task<IActionResult> DeleteDeck(Guid deckId)
    {
        await _mediator.Send(new DeleteDeckCommand(GetUserId(), deckId));
        return NoContent();
    }

    [HttpGet("{deckId}/cards")]
    public async Task<IActionResult> GetCardFromDeck(Guid deckId)
    {
        var response = await _mediator.Send(new GetCardFromDeckQuery(GetUserId(), deckId));
        return Ok(response);
    }

    [HttpGet("{deckId}/cards/due")]
    public async Task<IActionResult> GetDue(Guid deckId)
    {
        //var response = await _cardService.GetAllDueCardsAsync(GetUserId());
        var response = await _mediator.Send(new GetAllDueCardsQuery(GetUserId(), deckId));
        return Ok(response);
    }

    private Guid GetUserId()
    {
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        return userId;
    }
}