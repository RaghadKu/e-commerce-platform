namespace ECommerce.SharedKernel.Security;

public interface IJwtRevocationStore
{
    Task RevokeTokenAsync(string jti, DateTimeOffset expiresAtUtc, CancellationToken ct = default);
    Task<bool> IsTokenRevokedAsync(string jti, CancellationToken ct = default);
}