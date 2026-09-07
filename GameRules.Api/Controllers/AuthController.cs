using GameRules.Api.DTOs.Auth;
using GameRules.Api.Models;
using GameRules.Api.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GameRules.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public AuthController(UserManager<ApplicationUser> userManager, ITokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    {
        var existing = await _userManager.FindByEmailAsync(dto.Email);
        if (existing is not null)
            return Conflict(new { message = "Email is already registered." });

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            DisplayName = dto.DisplayName,
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

        // Every registered user can edit content.
        await _userManager.AddToRoleAsync(user, AppRoles.Editor);

        return await BuildResponse(user);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user is null || !await _userManager.CheckPasswordAsync(user, dto.Password))
            return Unauthorized(new { message = "Invalid email or password." });

        return await BuildResponse(user);
    }

    /// <summary>
    /// wuppo.dev single-sign-on. Wisselt het portal-cookie (wuppo_sso, RS256)
    /// in voor een games-JWT. De backend verifieert het cookie zelf tegen hello's
    /// JWKS — geen gedeeld geheim, geen PHP. Onbekende gebruiker → JIT aangemaakt.
    /// </summary>
    [HttpPost("sso")]
    public async Task<ActionResult<AuthResponseDto>> Sso([FromServices] IWuppoSsoService sso)
    {
        var identity = await sso.ValidateAsync(Request.Cookies["wuppo_sso"]);
        if (identity is null)
            return Unauthorized(new { message = "No valid wuppo.dev SSO session." });

        var (email, name) = identity.Value;

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = string.IsNullOrWhiteSpace(name) ? email : name,
                EmailConfirmed = true,
            };
            var result = await _userManager.CreateAsync(user);
            if (!result.Succeeded)
                return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

            await _userManager.AddToRoleAsync(user, AppRoles.Editor);
        }

        return await BuildResponse(user);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AuthResponseDto>> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Unauthorized();

        return await BuildResponse(user);
    }

    private async Task<ActionResult<AuthResponseDto>> BuildResponse(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var token = _tokenService.CreateToken(user, roles);
        return Ok(new AuthResponseDto(token, user.Email ?? string.Empty, user.DisplayName, roles));
    }
}
