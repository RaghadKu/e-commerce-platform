using ECommerce.SharedKernel.Security;

using StackExchange.Redis;

namespace ECommerce.Modules.Users.Infrastructure;

internal sealed class RedisJwtRevocationStore(IConnectionMultiplexer redis) : IJwtRevocationStore
{
    private const string KeyPrefix = "jwt:revoked:";

    public async Task RevokeTokenAsync(string jti, DateTimeOffset expiresAtUtc, CancellationToken ct = default)
    {
        var ttl = expiresAtUtc - DateTimeOffset.UtcNow;
        if (ttl <= TimeSpan.Zero)
            return;

        var db = redis.GetDatabase();
        await db.StringSetAsync($"{KeyPrefix}{jti}", "1", ttl);
    }

    public async Task<bool> IsTokenRevokedAsync(string jti, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(jti))
            return true;

        var db = redis.GetDatabase();
        return await db.KeyExistsAsync($"{KeyPrefix}{jti}");
    }
}