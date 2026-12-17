using Microsoft.AspNetCore.DataProtection;

namespace VetCare.Web.Security;

public class McpTokenService
{
    private readonly ITimeLimitedDataProtector _protector;

    public McpTokenService(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider
            .CreateProtector("VetCare.McpBearerToken")
            .ToTimeLimitedDataProtector();
    }

    public string CreateToken(string userId, TimeSpan lifetime)
        => _protector.Protect(userId, lifetime);

    public string? ValidateToken(string token)
    {
        try { return _protector.Unprotect(token); }
        catch { return null; }
    }
}
