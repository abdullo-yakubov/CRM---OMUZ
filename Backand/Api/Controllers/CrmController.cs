using Application.Dto;
using Application.Features.Analytics;
using Application.Features.Finance;
using Application.Features.Leads;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController, Route("api/v1/leads"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
public sealed class LeadsController(ISender sender) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<PageResult<LeadDto>>> List(int page = 1, int pageSize = 20, LeadStatus? status = null, string? search = null, CancellationToken ct = default) => Ok(await sender.Send(new GetLeadsQuery(Math.Max(page, 1), Math.Clamp(pageSize, 1, 100), status, search), ct));
    [HttpPost] public async Task<ActionResult<LeadDto>> Create(CreateLeadRequest request, CancellationToken ct) => Ok(await sender.Send(new CreateLeadCommand(request), ct));
    [HttpPost("{id:guid}/status")] public async Task<IActionResult> Status(Guid id, ChangeLeadStatusRequest request, CancellationToken ct) { await sender.Send(new ChangeLeadStatusCommand(id, request), ct); return NoContent(); }
    [HttpPost("{id:guid}/convert")] public async Task<ActionResult<object>> Convert(Guid id, CancellationToken ct) => Ok(new { studentId = await sender.Send(new ConvertLeadCommand(id), ct) });
}

[ApiController, Route("api/v1/finance"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
public sealed class FinanceController(ISender sender) : ControllerBase
{
    [HttpGet("debtors")] public async Task<ActionResult<IReadOnlyList<DebtorDto>>> Debtors(int take = 50, CancellationToken ct = default) => Ok(await sender.Send(new GetDebtorsQuery(take), ct));
}

[ApiController, Route("api/v1/analytics"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
public sealed class AnalyticsController(ISender sender) : ControllerBase
{
    [HttpGet("at-risk-students")] public async Task<ActionResult<IReadOnlyList<AtRiskStudentDto>>> AtRisk(RiskLevel minLevel = RiskLevel.Medium, int take = 50, CancellationToken ct = default) => Ok(await sender.Send(new GetAtRiskStudentsQuery(minLevel, take), ct));
    [HttpGet("risk-trend")] public async Task<ActionResult<IReadOnlyList<RiskTrendPoint>>> RiskTrend(int days = 30, CancellationToken ct = default) => Ok(await sender.Send(new GetRiskTrendQuery(days), ct));
}

[ApiController, Route("api/v1/automation"), Authorize(Roles = "SuperAdmin,Admin")]
public sealed class AutomationController(ISender sender) : ControllerBase
{
    [HttpPost("run")] public async Task<ActionResult<Application.Features.Automation.AutomationResult>> Run(CancellationToken ct) => Ok(await sender.Send(new Application.Features.Automation.RunAutomationCommand(), ct));
}
