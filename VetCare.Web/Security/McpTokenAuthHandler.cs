using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetCare.Web.Models.Entities;

namespace VetCare.Web.Security;

public class McpTokenAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpBearer";
    private readonly McpTokenService _tokenService;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpTokenAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        McpTokenService tokenService,
        UserManager<ApplicationUser> userManager) : base(options, logger, encoder)
    {
        _tokenService = tokenService;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var userId = _tokenService.ValidateToken(header["Bearer ".Length..].Trim());
        if (string.IsNullOrEmpty(userId))
            return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş MCP token.");

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return AuthenticateResult.Fail("Kullanıcı bulunamadı.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };
        foreach (var role in await _userManager.GetRolesAsync(user))
            claims.Add(new Claim(ClaimTypes.Role, role));

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name)), Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }
}
