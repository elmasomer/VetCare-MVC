using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetCare.Web.Models.Entities;
using VetCare.Web.Security;

namespace VetCare.Web.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthTokenController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly McpTokenService _tokenService;

    public AuthTokenController(UserManager<ApplicationUser> userManager, McpTokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    public record TokenRequest(string Email, string Password);

    [HttpPost("token")]
    public async Task<IActionResult> CreateToken([FromBody] TokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "E-posta ve şifre zorunludur." });

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
            return Unauthorized(new { message = "Geçersiz e-posta veya şifre." });

        var token = _tokenService.CreateToken(user.Id, TimeSpan.FromHours(24));
        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new { token, email = user.Email, roles, expiresInHours = 24 });
    }
}
