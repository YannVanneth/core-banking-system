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
[Route("api/v1/accounts")]
[Produces("application/json")]
public class BankAccountController(IBankAccountService bankAccountService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthPolicies.RequireStaff)]
    [ProducesResponseType(typeof(PagedResult<BankAccountResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BankAccountResponse>>> GetAll(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] Guid? customerId = null,
        [FromQuery] AccountStatus? status = null,
        [FromQuery] AccountType? accountType = null,
        [FromQuery] Currency? currency = null,
        CancellationToken cancellationToken = default)
    {
        var result = await bankAccountService.GetAllAsync(
            page,
            pageSize,
            customerId,
            status,
            accountType,
            currency,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BankAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankAccountResponse>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var account = await bankAccountService.GetByIdAsync(id, cancellationToken);
        return account is null ? NotFound() : Ok(account);
    }

    [HttpGet("by-number/{accountNumber}")]
    [ProducesResponseType(typeof(BankAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankAccountResponse>> GetByAccountNumber(
        string accountNumber,
        CancellationToken cancellationToken = default)
    {
        var account = await bankAccountService.GetByAccountNumberAsync(accountNumber, cancellationToken);
        return account is null ? NotFound() : Ok(account);
    }

    [HttpGet("{id:guid}/balance")]
    [ProducesResponseType(typeof(AccountBalanceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountBalanceResponse>> GetBalance(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var balance = await bankAccountService.GetBalanceAsync(id, cancellationToken);
        return balance is null ? NotFound() : Ok(balance);
    }

    [HttpPost]
    [Authorize(Policy = AuthPolicies.RequireStaff)]
    [ProducesResponseType(typeof(BankAccountResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BankAccountResponse>> OpenAccount(
        [FromBody] OpenBankAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await bankAccountService.OpenAccountAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/freeze")]
    [Authorize(Policy = AuthPolicies.RequireStaff)]
    [ProducesResponseType(typeof(BankAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankAccountResponse>> Freeze(Guid id, CancellationToken cancellationToken = default)
    {
        var updated = await bankAccountService.FreezeAsync(id, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPost("{id:guid}/unfreeze")]
    [Authorize(Policy = AuthPolicies.RequireStaff)]
    [ProducesResponseType(typeof(BankAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankAccountResponse>> Unfreeze(Guid id, CancellationToken cancellationToken = default)
    {
        var updated = await bankAccountService.UnfreezeAsync(id, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPost("{id:guid}/block")]
    [Authorize(Policy = AuthPolicies.RequireStaff)]
    [ProducesResponseType(typeof(BankAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankAccountResponse>> Block(Guid id, CancellationToken cancellationToken = default)
    {
        var updated = await bankAccountService.BlockAsync(id, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = AuthPolicies.RequireStaff)]
    [ProducesResponseType(typeof(BankAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankAccountResponse>> Close(Guid id, CancellationToken cancellationToken = default)
    {
        var updated = await bankAccountService.CloseAsync(id, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }
}
