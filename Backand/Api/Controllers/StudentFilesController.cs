using System.Security.Cryptography;
using Application.Abstractions;
using Application.Common;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController, Route("api/v1/students"), Authorize]
public sealed class StudentFilesController(OmuzDbContext db, ICurrentUser user, IConfiguration configuration) : ControllerBase
{
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase) { "application/pdf", "image/jpeg", "image/png" };

    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult> History(Guid id, CancellationToken ct)
    { await EnsureStudent(id, ct); var status = await db.StudentStatusHistoriesSet.AsNoTracking().Where(x => x.StudentId == id).OrderByDescending(x => x.ChangedAt).ToListAsync(ct); var transfers = await db.StudentTransfersSet.AsNoTracking().Where(x => x.StudentId == id).OrderByDescending(x => x.TransferDate).ToListAsync(ct); return Ok(new { status, transfers }); }

    [HttpGet("{id:guid}/documents")]
    public async Task<ActionResult> Documents(Guid id, CancellationToken ct) { await EnsureStudent(id, ct); return Ok(await db.StudentDocuments.AsNoTracking().Where(x => x.StudentId == id).ToListAsync(ct)); }

    [HttpPost("{id:guid}/documents"), RequestSizeLimit(10_000_000), Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<StudentDocument>> Upload(Guid id, [FromForm] UploadStudentDocumentRequest request, CancellationToken ct)
    {
        var file = request.File;
        await EnsureStudent(id, ct); if (file.Length is 0 or > 10_000_000 || !AllowedTypes.Contains(file.ContentType)) throw new ConflictException("Unsupported or oversized file.");
        var extension = file.ContentType switch { "application/pdf" => ".pdf", "image/jpeg" => ".jpg", "image/png" => ".png", _ => throw new ConflictException("Unsupported file.") };
        var stored = $"{Guid.NewGuid():N}{extension}"; var root = configuration["Files:Root"] ?? Path.Combine(AppContext.BaseDirectory, "data", "uploads"); Directory.CreateDirectory(root); var path = Path.Combine(root, stored);
        await using (var output = System.IO.File.Create(path)) await file.CopyToAsync(output, ct);
        await using var input = System.IO.File.OpenRead(path); var hash = Convert.ToHexString(await SHA256.HashDataAsync(input, ct));
        var record = new FileRecord { OriginalName = Path.GetFileName(file.FileName), StoredName = stored, ContentType = file.ContentType, Size = file.Length, Path = path, Sha256 = hash, CreatedBy = user.UserId };
        var document = new StudentDocument { StudentId = id, Type = request.Type, Number = request.Number, ExpiresOn = request.ExpiresOn, FileRecordId = record.Id, CreatedBy = user.UserId }; db.Files.Add(record); db.StudentDocuments.Add(document); await db.SaveChangesAsync(ct); return Ok(document);
    }

    [HttpGet("documents/{documentId:guid}/download")]
    public async Task<IActionResult> Download(Guid documentId, CancellationToken ct)
    { var doc = await db.StudentDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == documentId, ct) ?? throw new NotFoundException("Document not found."); await EnsureStudent(doc.StudentId, ct); var file = await db.Files.AsNoTracking().SingleAsync(x => x.Id == doc.FileRecordId, ct); if (!System.IO.File.Exists(file.Path)) throw new NotFoundException("File not found."); return PhysicalFile(file.Path, file.ContentType, file.OriginalName); }

    private async Task EnsureStudent(Guid id, CancellationToken ct) { var exists = await db.StudentsSet.AnyAsync(x => x.Id == id && (user.IsSuperAdmin || x.BranchId == user.BranchId), ct); if (!exists) throw new NotFoundException("Student not found."); }

    public sealed class UploadStudentDocumentRequest
    {
        public required IFormFile File { get; init; }
        public required string Type { get; init; }
        public string? Number { get; init; }
        public DateOnly? ExpiresOn { get; init; }
    }
}
