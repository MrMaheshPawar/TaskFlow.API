using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskFlow.API.Data;
using TaskFlow.API.DTOs;
using TaskFlow.API.Models;
using TaskFlow.API.Services;

namespace TaskFlow.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IJwtService _jwtService;
        private readonly PasswordHasher<User> _passwordHasher = new();

        public AuthController(AppDbContext context, IJwtService jwtService)
        {
            _context = context;
            _jwtService = jwtService;
        }

        // POST: api/Auth/register
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            // 1. Email clean kar
            var email = dto.Email.Trim().ToLower();

            // 2. Ha email database madhe aadhi pasun aahe ka check kar
            var emailExists = await _context.Users.AnyAsync(u => u.Email == email);
            if (emailExists)
            {
                return BadRequest(new { message = "Email already registered." });
            }

            // 3. Navin User object banav (Role fakta Admin kiva Employee thev)
            var user = new User
            {
                FullName = dto.FullName.Trim(),
                Email = email,
                Role = dto.Role == "Admin" ? "Admin" : "Employee"
            };

            // 4. Plain password la Hash madhe convert kar
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

            // 5. SQL Server madhe save kar
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // 6. JWT Token banav ani Response pathav
            var token = _jwtService.GenerateToken(user);

            return Ok(new AuthResponseDto
            {
                Token = token,
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role
            });
        }

        // POST: api/Auth/login
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            // 1. Email clean kar
            var email = dto.Email.Trim().ToLower();

            // 2. Database madhun tya email cha user shodh
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            // 3. User ne taklela password ani SQL madhla hash match kar
            var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
            if (verificationResult == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            // 4. Sagla barobar asel tar JWT Token banav ani return kar
            var token = _jwtService.GenerateToken(user);

            return Ok(new AuthResponseDto
            {
                Token = token,
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role
            });
        }

        // GET: api/Auth/me (JWT Token test karnyasathi Locked Endpoint)
        [Authorize]
        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var fullName = User.FindFirstValue(ClaimTypes.Name);
            var email = User.FindFirstValue(ClaimTypes.Email);
            var role = User.FindFirstValue(ClaimTypes.Role);

            return Ok(new
            {
                Message = "JWT Token valid aahe!",
                UserId = userId,
                FullName = fullName,
                Email = email,
                Role = role
            });
        }
    }
}