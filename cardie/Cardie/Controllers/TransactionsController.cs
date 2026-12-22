using Cardie.DTOs;
using Cardie.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cardie.Controllers;

[ApiController]
public class TransactionsController(ITransactionService transactionService) : ControllerBase
{
    /// <summary>Requirement #2 — Store a purchase transaction for a card.</summary>
    [HttpPost("cards/{cardId}/transactions")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateTransaction(Guid cardId, [FromBody] CreateTransactionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            return BadRequest("Description is required.");
        if (request.Amount <= 0)
            return BadRequest("Amount must be greater than zero.");

        try
        {
            var id = await transactionService.CreateTransactionAsync(cardId, request);
            return CreatedAtAction(nameof(GetTransaction), new { transactionId = id }, new { id });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    /// <summary>Requirement #3 — Retrieve a transaction converted to a specified currency.</summary>
    [HttpGet("transactions/{transactionId}")]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GetTransaction(Guid transactionId, [FromQuery] string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
            return BadRequest("Currency is required.");

        try
        {
            var transaction = await transactionService.GetTransactionAsync(transactionId, currency);
            return Ok(transaction);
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
