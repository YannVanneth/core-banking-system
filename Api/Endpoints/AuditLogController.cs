using System.ComponentModel.DataAnnotations;
using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Application.Common.Security;
using CoreBankingSystem.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreBankingSystem.Api.Endpoints;

[ApiController]
[Authorize(Policy = AuthPolicies.RequireAdmin)]
[Route("api/v1/audit-logs")]
[Produces("application/json")]
public class AuditLogController(IAuditLogService auditLogService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AuditLogResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditLogResponse>>> GetAll(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] string? entityName = null,
        [FromQuery] Guid? entityId = null,
        [FromQuery] string? action = null,
        [FromQuery] string? performedBy = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        var result = await auditLogService.GetAllAsync(
            page,
            pageSize,
            entityName,
            entityId,
            action,
            performedBy,
            from,
            to,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AuditLogResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuditLogResponse>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var log = await auditLogService.GetByIdAsync(id, cancellationToken);
        return log is null ? NotFound() : Ok(log);
    }

    [HttpGet("entities/{entityName}/{entityId:guid}")]
    [ProducesResponseType(typeof(IReadOnlyList<AuditLogResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AuditLogResponse>>> GetByEntity(
        string entityName,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        var logs = await auditLogService.GetByEntityAsync(entityName, entityId, cancellationToken);
        return Ok(logs);
    }
}
