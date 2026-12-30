using System.ComponentModel.DataAnnotations;
using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Application.Common.Security;
using CoreBankingSystem.Application.Interfaces;
using CoreBankingSystem.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreBankingSystem.Api.Endpoints;

[ApiController]
[Authorize(Policy = AuthPolicies.RequireAuthenticated)]
[Route("api/v1/ledger")]
[Produces("application/json")]
public class LedgerController(ILedgerService ledgerService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthPolicies.RequireStaff)]
    [ProducesResponseType(typeof(PagedResult<LedgerEntryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<LedgerEntryResponse>>> GetEntries(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] Guid? accountId = null,
        [FromQuery] Guid? transactionId = null,
        [FromQuery] LedgerEntryType? entryType = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        var result = await ledgerService.GetEntriesAsync(
            page,
            pageSize,
            accountId,
            transactionId,
            entryType,
            from,
            to,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = AuthPolicies.RequireStaff)]
    [ProducesResponseType(typeof(LedgerEntryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LedgerEntryResponse>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var entry = await ledgerService.GetByIdAsync(id, cancellationToken);
        return entry is null ? NotFound() : Ok(entry);
    }

    [HttpGet("accounts/{accountId:guid}/statement")]
    [ProducesResponseType(typeof(PagedResult<LedgerEntryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<LedgerEntryResponse>>> GetAccountStatement(
        Guid accountId,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        var statement = await ledgerService.GetAccountStatementAsync(
            accountId,
            page,
            pageSize,
            from,
            to,
            cancellationToken);

        return Ok(statement);
    }

    [HttpGet("transactions/{transactionId:guid}")]
    [ProducesResponseType(typeof(IReadOnlyList<LedgerEntryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LedgerEntryResponse>>> GetByTransactionId(
        Guid transactionId,
        CancellationToken cancellationToken = default)
    {
        var entries = await ledgerService.GetByTransactionIdAsync(transactionId, cancellationToken);
        return Ok(entries);
    }
}
