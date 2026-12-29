using System.ComponentModel.DataAnnotations;
using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Application.Interfaces;
using CoreBankingSystem.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CoreBankingSystem.Api.Endpoints;

[ApiController]
[Route("api/v1/transactions")]
[Produces("application/json")]
public class TransactionController(ITransactionService transactionService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TransactionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TransactionResponse>>> GetAll(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] Guid? accountId = null,
        [FromQuery] TransactionType? type = null,
        [FromQuery] TransactionStatus? status = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        var result = await transactionService.GetAllAsync(
            page,
            pageSize,
            accountId,
            type,
            status,
            from,
            to,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionResponse>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var transaction = await transactionService.GetByIdAsync(id, cancellationToken);
        return transaction is null ? NotFound() : Ok(transaction);
    }

    [HttpGet("by-reference/{referenceNumber}")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionResponse>> GetByReference(
        string referenceNumber,
        CancellationToken cancellationToken = default)
    {
        var transaction = await transactionService.GetByReferenceAsync(referenceNumber, cancellationToken);
        return transaction is null ? NotFound() : Ok(transaction);
    }

    [HttpPost("deposit")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TransactionResponse>> Deposit(
        [FromHeader(Name = "Idempotency-Key"), Required] string idempotencyKey,
        [FromBody] DepositRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await transactionService.DepositAsync(request, idempotencyKey, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("withdraw")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TransactionResponse>> Withdraw(
        [FromHeader(Name = "Idempotency-Key"), Required] string idempotencyKey,
        [FromBody] WithdrawalRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await transactionService.WithdrawAsync(request, idempotencyKey, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("transfer")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TransactionResponse>> Transfer(
        [FromHeader(Name = "Idempotency-Key"), Required] string idempotencyKey,
        [FromBody] TransferRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await transactionService.TransferAsync(request, idempotencyKey, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/reverse")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionResponse>> Reverse(
        Guid id,
        [FromHeader(Name = "Idempotency-Key"), Required] string idempotencyKey,
        [FromBody] ReverseTransactionRequest request,
        CancellationToken cancellationToken = default)
    {
        var reversed = await transactionService.ReverseAsync(id, request, idempotencyKey, cancellationToken);
        return reversed is null ? NotFound() : Ok(reversed);
    }
}
