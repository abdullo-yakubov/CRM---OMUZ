using Application.Dto;
using Application.Features.Academic;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController, Route("api/v1/groups"), Authorize]
public sealed class GroupsController(ISender sender) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<PageResult<GroupDto>>> List(int page = 1, int pageSize = 20, Guid? branchId = null, CancellationToken ct = default) => Ok(await sender.Send(new GetGroupsQuery(page, Math.Clamp(pageSize, 1, 100), branchId), ct));
    [HttpPost, Authorize(Roles = "SuperAdmin,Admin,Manager")] public async Task<ActionResult<GroupDto>> Create(CreateGroupRequest request, CancellationToken ct) => Ok(await sender.Send(new CreateGroupCommand(request), ct));
}

[ApiController, Route("api/v1/enrollments"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
public sealed class EnrollmentsController(ISender sender) : ControllerBase
{
    [HttpPost] public async Task<ActionResult<object>> Create(EnrollmentRequest request, CancellationToken ct) => Ok(new { id = await sender.Send(new EnrollStudentCommand(request), ct) });
}
