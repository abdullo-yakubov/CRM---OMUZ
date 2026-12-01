using Application.Dto;
using Application.Features.Academic;
using Application.Features.Students;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController, Route("api/v1/students"), Authorize]
public sealed class StudentsController(ISender sender) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<PageResult<StudentDto>>> List(int page = 1, int pageSize = 20, string? search = null, StudentStatus? status = null, Guid? branchId = null, CancellationToken ct = default) => Ok(await sender.Send(new GetStudentsQuery(page, Math.Clamp(pageSize, 1, 100), search, status, branchId), ct));
    [HttpGet("{id:guid}")] public async Task<ActionResult<StudentDto>> Get(Guid id, CancellationToken ct) => Ok(await sender.Send(new GetStudentQuery(id), ct));
    [HttpPost, Authorize(Roles = "SuperAdmin,Admin,Manager")] public async Task<ActionResult<StudentDto>> Create(CreateStudentRequest request, CancellationToken ct) { var result = await sender.Send(new CreateStudentCommand(request), ct); return CreatedAtAction(nameof(Get), new { id = result.Id }, result); }
    [HttpPut("{id:guid}"), Authorize(Roles = "SuperAdmin,Admin,Manager")] public async Task<ActionResult<StudentDto>> Update(Guid id, UpdateStudentRequest request, CancellationToken ct) => Ok(await sender.Send(new UpdateStudentCommand(id, request), ct));
    [HttpDelete("{id:guid}"), Authorize(Roles = "SuperAdmin,Admin")] public async Task<IActionResult> Archive(Guid id, CancellationToken ct) { await sender.Send(new ArchiveStudentCommand(id), ct); return NoContent(); }
    [HttpPost("{id:guid}/status"), Authorize(Roles = "SuperAdmin,Admin,Manager")] public async Task<IActionResult> Status(Guid id, ChangeStudentStatusRequest request, CancellationToken ct) { await sender.Send(new ChangeStudentStatusCommand(id, request), ct); return NoContent(); }
    [HttpPost("{id:guid}/transfer"), Authorize(Roles = "SuperAdmin,Admin,Manager")] public async Task<ActionResult<object>> Transfer(Guid id, TransferStudentRequest request, CancellationToken ct) => Ok(new { id = await sender.Send(new TransferStudentCommand(id, request), ct) });
}
