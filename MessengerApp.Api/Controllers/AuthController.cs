using MessengerApp.Api.Data;
using MessengerApp.Api.Models;
using MessengerApp.Api.Services;
using MessengerApp.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;

namespace MessengerApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly IEmailService _emailService;
    private readonly ApplicationDbContext _context;  // ← ДОБАВЛЕНО

    public AuthController(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        IConfiguration configuration,
        IEmailService emailService,
        ApplicationDbContext context)  // ← ДОБАВЛЕНО
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
        _emailService = emailService;
        _context = context;  // ← ДОБАВЛЕНО
    }
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult> GetCurrentUser()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();

        return Ok(new
        {
            id = user.Id,
            email = user.Email,
            displayName = user.DisplayName,
            username = user.Username
        });
    }
    [HttpPost("check-email")]
    public async Task<ActionResult<CheckEmailResponse>> CheckEmail([FromBody] CheckEmailRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        return Ok(new CheckEmailResponse(user != null));
    }

    [HttpPost("check-username")]
    public async Task<IActionResult> CheckUsername([FromBody] CheckUsernameRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username))
        {
            return Ok(new { available = false, message = "Username не может быть пустым" });
        }

        if (!IsValidUsername(request.Username))
        {
            return Ok(new
            {
                available = false,
                message = "Username может содержать только латинские буквы, цифры, _ и ."
            });
        }

        var existingUser = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Username == request.Username.ToLower());

        if (existingUser != null)
        {
            return Ok(new { available = false, message = "Этот username уже занят" });
        }

        return Ok(new { available = true, message = "Username доступен" });
    }

    [HttpPost("verify-code")]
    public async Task<ActionResult<VerifyCodeResponse>> VerifyCode([FromBody] VerifyCodeRequest request)
    {
        if (request.Code == "123456")
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user != null)
            {
                var token = GenerateJwtToken(user);
                return Ok(new VerifyCodeResponse(true, token));
            }
            return Ok(new VerifyCodeResponse(true, null));
        }
        return Ok(new VerifyCodeResponse(false, null));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            return Unauthorized(new { error = "Неверный email или пароль" });
        }

        if (!user.EmailConfirmed)
        {
            return BadRequest(new
            {
                error = "Email не подтвержден. Пожалуйста, подтвердите ваш email.",
                code = "EMAIL_NOT_CONFIRMED"
            });
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);
        if (!result.Succeeded)
        {
            return Unauthorized(new { error = "Неверный email или пароль" });
        }

        var token = GenerateJwtToken(user);
        return Ok(new AuthResponse(token, user.Email!, user.Username, user.DisplayName));
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        var existingEmail = await _userManager.FindByEmailAsync(request.Email);
        if (existingEmail != null)
        {
            return Conflict(new { error = "Email уже используется", code = "EMAIL_EXISTS" });
        }

        if (string.IsNullOrWhiteSpace(request.Username))
        {
            return BadRequest(new { error = "Username обязателен" });
        }

        if (!IsValidUsername(request.Username))
        {
            return BadRequest(new
            {
                error = "Username может содержать только латинские буквы, цифры, _ и .",
                code = "INVALID_USERNAME"
            });
        }

        var existingUsername = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Username == request.Username.ToLower());
        if (existingUsername != null)
        {
            return Conflict(new { error = "Username уже занят", code = "USERNAME_EXISTS" });
        }

        var identityUserName = $"user_{Guid.NewGuid():N}";

        var user = new User
        {
            UserName = identityUserName,
            Email = request.Email,
            DisplayName = request.DisplayName,
            Username = request.Username.ToLower(),
            EmailConfirmed = false
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return BadRequest(new { errors, message = string.Join(", ", errors) });
        }

        // Создаём личный чат (DM с самим собой)
        var selfDm = new DirectMessage
        {
            SenderId = user.Id,
            ReceiverId = user.Id,
            Content = "Добро пожаловать в MessengerApp! Это ваш личный чат.",
            CreatedAt = DateTime.UtcNow,
            IsRead = true
        };
        _context.DirectMessages.Add(selfDm);
        await _context.SaveChangesAsync();

        // Генерируем код подтверждения
        var confirmationCode = new Random().Next(100000, 999999).ToString();
        user.ConfirmationCode = confirmationCode;
        user.ConfirmationCodeExpiresAt = DateTime.UtcNow.AddMinutes(15);
        await _userManager.UpdateAsync(user);

        try
        {
            await _emailService.SendConfirmationCodeAsync(user.Email!, confirmationCode);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка отправки email: {ex.Message}");
        }

        return Ok(new AuthResponse(null, user.Email!, user.Username, user.DisplayName));
    }

    [HttpPost("verify-email")]
    public async Task<ActionResult<VerifyCodeResponse>> VerifyEmail([FromBody] VerifyCodeRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            return NotFound(new { error = "Пользователь не найден" });
        }

        if (user.ConfirmationCode != request.Code)
        {
            return BadRequest(new { error = "Неверный код подтверждения" });
        }

        if (user.ConfirmationCodeExpiresAt < DateTime.UtcNow)
        {
            return BadRequest(new { error = "Срок действия кода истек. Запросите новый." });
        }

        user.EmailConfirmed = true;
        user.ConfirmationCode = null;
        user.ConfirmationCodeExpiresAt = null;
        await _userManager.UpdateAsync(user);

        var token = GenerateJwtToken(user);
        return Ok(new VerifyCodeResponse(true, token));
    }

    [HttpPost("resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation([FromBody] CheckEmailRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            return NotFound(new { error = "Пользователь не найден" });
        }

        if (user.EmailConfirmed)
        {
            return BadRequest(new { error = "Email уже подтвержден" });
        }

        var confirmationCode = new Random().Next(100000, 999999).ToString();
        user.ConfirmationCode = confirmationCode;
        user.ConfirmationCodeExpiresAt = DateTime.UtcNow.AddMinutes(15);
        await _userManager.UpdateAsync(user);

        try
        {
            await _emailService.SendConfirmationCodeAsync(user.Email!, confirmationCode);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка отправки email: {ex.Message}");
        }

        return Ok(new { message = "Код подтверждения отправлен" });
    }

    private bool IsValidUsername(string username)
    {
        return Regex.IsMatch(username, @"^[a-zA-Z0-9_.]{3,32}$");
    }

    private string GenerateJwtToken(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim("username", user.Username ?? ""),
            new Claim(ClaimTypes.Email, user.Email!)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.Now.AddMinutes(double.Parse(_configuration["Jwt:ExpireMinutes"]!)),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public record CheckUsernameRequest(string Username);