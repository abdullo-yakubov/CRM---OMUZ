using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Application.Abstractions;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Auth;

public sealed class TokenService(OmuzDbContext db, UserManager<ApplicationUser> users, IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public async Task<AuthTokens> CreateAsync(Guid userId, string userName, IEnumerable<string> roles, IEnumerable<string> permissions, IEnumerable<Guid> branches, Guid? familyId, CancellationToken ct)
    {
        var sessionId = Guid.NewGuid();
        var expires = DateTimeOffset.UtcNow.AddMinutes(_options.AccessMinutes);
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, userId.ToString()), new(JwtRegisteredClaimNames.UniqueName, userName), new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), new("session_id", sessionId.ToString()) };
        claims.AddRange(roles.Select(x => new Claim(ClaimTypes.Role, x)));
        claims.AddRange(permissions.Distinct().Select(x => new Claim("permission", x)));
        claims.AddRange(branches.Distinct().Select(x => new Claim("branch", x.ToString())));
        var descriptor = new SecurityTokenDescriptor { Issuer = _options.Issuer, Audience = _options.Audience, Subject = new ClaimsIdentity(claims), Expires = expires.UtcDateTime, SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)), SecurityAlgorithms.HmacSha256) };
        var access = new JsonWebTokenHandler().CreateToken(descriptor);
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        db.RefreshTokens.Add(new RefreshTokenRecord { UserId = userId, TokenHash = Hash(refresh), FamilyId = familyId ?? Guid.NewGuid(), SessionId = sessionId, ExpiresAt = DateTimeOffset.UtcNow.AddDays(_options.RefreshDays) });
        await db.SaveChangesAsync(ct);
        return new AuthTokens(access, refresh, expires);
    }

    public async Task<AuthTokens?> RotateAsync(string refreshToken, CancellationToken ct)
    {
        var hash = Hash(refreshToken);
        var record = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (record is null || record.RevokedAt.HasValue || record.ExpiresAt <= DateTimeOffset.UtcNow) return null;
        if (record.IsUsed)
        {
            var family = await db.RefreshTokens.Where(x => x.FamilyId == record.FamilyId && !x.RevokedAt.HasValue).ToListAsync(ct);
            foreach (var token in family) token.RevokedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct); return null;
        }
        record.IsUsed = true; record.RevokedAt = DateTimeOffset.UtcNow;
        var user = await users.FindByIdAsync(record.UserId.ToString());
        if (user is null || !user.IsActive) return null;
        var roles = await users.GetRolesAsync(user);
        var roleIds = await db.Roles.Where(x => roles.Contains(x.Name!)).Select(x => x.Id.ToString()).ToListAsync(ct);
        var permissions = await (from rp in db.RolePermissions join p in db.Permissions on rp.PermissionId equals p.Id where roleIds.Contains(rp.RoleId) select p.Name).Distinct().ToListAsync(ct);
        var branches = await db.UserBranches.Where(x => x.UserId == user.Id).Select(x => x.BranchId).ToListAsync(ct);
        var result = await CreateAsync(user.Id, user.UserName!, roles, permissions, branches, record.FamilyId, ct);
        record.ReplacedByHash = Hash(result.RefreshToken); await db.SaveChangesAsync(ct); return result;
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken ct)
    {
        var hash = Hash(refreshToken); var record = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (record is not null && !record.RevokedAt.HasValue) { record.RevokedAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct); }
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
