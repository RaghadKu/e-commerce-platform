using ECommerce.Modules.Users.Domain;
using ECommerce.Modules.Users.Infrastructure;
using ECommerce.SharedKernel.Exceptions;
using ECommerce.SharedKernel.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using System.IdentityModel.Tokens.Jwt;

namespace ECommerce.Modules.Users.Application;

public interface IAuthService
{
    Task<UserDto> RegisterAsync(RegisterRequest request);
    Task<LoginResponse> LoginAsync(LoginRequest request);
    Task LogoutAsync(string? bearerToken, CancellationToken ct = default);
}

internal sealed class AuthService(
    UserManager<ApplicationUser> userManager, 
    JwtTokenGenerator tokenGenerator,
    IJwtRevocationStore revocationStore) : IAuthService
{
    private const string LockedMessage =
        "Too many failed login attempts. The account is temporarily locked. Try again later.";

    public async Task<UserDto> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        (await userManager.CreateAsync(user, request.Password)).ThrowIfFailed();

        var addRole = await userManager.AddToRoleAsync(user, AppRoles.Customer);
        if (!addRole.Succeeded)
        {
            await userManager.DeleteAsync(user);
            addRole.ThrowIfFailed();
        }

        return ToDto(user, [AppRoles.Customer]);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim())
                   ?? throw new UnauthorizedException("Invalid email or password.");

        if (await userManager.IsLockedOutAsync(user))
            throw new LockedException(LockedMessage);

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);

            if (await userManager.IsLockedOutAsync(user))
                throw new LockedException(LockedMessage);

            throw new UnauthorizedException("Invalid email or password.");
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var roles = await userManager.GetRolesAsync(user);
        var (token, expires) = tokenGenerator.Generate(user, roles);

        return new LoginResponse(token, "Bearer", expires, ToDto(user, roles));
    }

    public async Task LogoutAsync(string? bearerToken, CancellationToken cancellationToken = default)
    {
        var rawToken = ExtractToken(bearerToken);
        if (string.IsNullOrWhiteSpace(rawToken))
            return;

        var handler = new JsonWebTokenHandler();
        if (!handler.CanReadToken(rawToken))
            return;

        var jwt = handler.ReadJsonWebToken(rawToken);
        var jti = jwt.GetPayloadValue<string>("jti");
        if (string.IsNullOrWhiteSpace(jti))
            return;

        var expiresAtUtc = jwt.ValidTo == DateTime.MinValue
            ? DateTimeOffset.UtcNow.AddMinutes(15)
            : new DateTimeOffset(DateTime.SpecifyKind(jwt.ValidTo, DateTimeKind.Utc));

        await revocationStore.RevokeTokenAsync(jti, expiresAtUtc, cancellationToken);
    }

    private static string? ExtractToken(string? authorizationHeaderOrToken)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeaderOrToken))
            return null;

        const string prefix = "Bearer ";
        return authorizationHeaderOrToken.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? authorizationHeaderOrToken[prefix.Length..].Trim()
            : authorizationHeaderOrToken.Trim();
    }

    internal static UserDto ToDto(ApplicationUser user, IEnumerable<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.FullName, roles.Order().ToList(), user.CreatedAtUtc);
}
