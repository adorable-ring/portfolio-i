using Cardie.DTOs;
using Cardie.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cardie.Controllers;

[ApiController]
[Route("cards")]
public class CardsController(ICardService cardService) : ControllerBase
{
    /// <summary>Requirement #1 — Create a card with a credit limit.</summary>
    [HttpPost]
    [ProducesResponseType<CardResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCard([FromBody] CreateCardRequest request)
    {
        if (request.CreditLimit <= 0)
            return BadRequest("Credit limit must be greater than zero.");

        var card = await cardService.CreateCardAsync(request);
        return CreatedAtAction(nameof(GetBalance), new { id = card.Id }, card);
    }

    /// <summary>Requirement #4 — Retrieve available balance converted to a specified currency.</summary>
    [HttpGet("{id}/balance")]
    [ProducesResponseType<BalanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GetBalance(Guid id, [FromQuery] string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
            return BadRequest("Currency is required.");

        try
        {
            var balance = await cardService.GetBalanceAsync(id, currency);
            return Ok(balance);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(ex.Message);
        }
    }
}
