using System.Security.Cryptography;
using System.Text;
using Company_Management_System.DTOs;
using Company_Management_System.Models;
using Company_Management_System.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Company_Management_System.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly CompanyContext _context;
    private readonly JwtTokenService _jwtService;

    public AuthController(CompanyContext context, JwtTokenService jwtService)
    {
        _context = context;
        _jwtService = jwtService;
    }

    private static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(bytes);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var username = dto.Username.Trim();
        var exists = await _context.Users.AnyAsync(u => u.Username == username);
        if (exists)
            return BadRequest(new { message = "Username already exists." });

        var user = new User
        {
            Username = username,
            PasswordHash = HashPassword(dto.Password),
            Role = string.IsNullOrWhiteSpace(dto.Role) ? "User" : dto.Role.Trim()
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Ok(new { message = "User registered successfully.", user.Id, user.Username, user.Role });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var username = dto.Username.Trim();
        var passwordHash = HashPassword(dto.Password);

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username && u.PasswordHash == passwordHash);

        if (user is null)
            return Unauthorized(new { message = "Invalid username or password." });

        var token = _jwtService.GenerateToken(user);
        return Ok(new { token, user.Username, user.Role });
    }
}