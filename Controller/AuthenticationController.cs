using AutoMapper;
using Challenges.Data;
using Challenges.DTOs;
using Challenges.Models;
using Challenges.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Challenges.Controller
{
    [Route("[action]/[controller]"), ApiController]
    public class AuthenticationController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly SampleDBContext _context;
        private readonly IMapper _mapper;
        private readonly IGenericServices<Product> _genericServices;
        private readonly ILogger<AuthenticationController> _logger; 
        private readonly IRefreshTokenService _refreshTokenService;
        public AuthenticationController(
            IConfiguration configuration,
            IGenericServices<Product> genericServices,
            SampleDBContext context,
            IMapper mapper,
            ILogger<AuthenticationController> logger,
            IRefreshTokenService refreshTokenService) 
        {
            _configuration = configuration;
            _context = context;
            _mapper = mapper;
            _genericServices = genericServices;
            _logger = logger;
            _refreshTokenService = refreshTokenService;
        }
       
        [HttpPost("register")]
        public async Task<IActionResult> RegisterAsync([FromBody] CreateUserDTO model)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Register failed - Invalid model state for email {Email}", model.Email);
                    return BadRequest(ModelState);
                }

                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
                if (existingUser != null)
                {
                    _logger.LogWarning("Register attempt with existing email {Email}", model.Email);
                    return Conflict(new { success = false, message = "Người dùng đã tồn tại." });
                }

                var hashedPassword = BCrypt.Net.BCrypt.HashPassword(model.Password);

                var user = new User
                {
                    Email = model.Email,
                    Password = hashedPassword,
                    FullName = model.FullName,
                    Age = model.Age,
                    Role = "Admin"
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                sw.Stop();
                _logger.LogInformation("User {Email} registered successfully in {Elapsed}ms", model.Email, sw.ElapsedMilliseconds);

                return Ok(new { success = true, data = new { user.Email, user.FullName } });
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError(ex, "Error during registration for {Email} after {Elapsed}ms", model.Email, sw.ElapsedMilliseconds);
                return BadRequest(new { success = false, message = "Lỗi không xác định: " + ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> LoginAsync([FromBody] LoginUserDTO model)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Login failed - Invalid model state for email {Email}", model.Email);
                    return BadRequest(ModelState);
                }

                var user = await _context.Users.FirstOrDefaultAsync(a => a.Email == model.Email);

                if (user == null)
                {
                    _logger.LogWarning("Login failed - Email not found {Email}", model.Email);
                    return Unauthorized(new { success = false, message = "Email hoặc mật khẩu không đúng." });
                }

                bool isPasswordValid = BCrypt.Net.BCrypt.Verify(model.Password, user.Password);
                if (!isPasswordValid)
                {
                    _logger.LogWarning("Login failed - Invalid password for {Email}", model.Email);
                    return Unauthorized(new { success = false, message = "Email hoặc mật khẩu không đúng." });
                }

                // sinh access + refresh token từ service
                var accessToken = _refreshTokenService.GenerateAccessTokenAsync(user).Result;
                var refreshToken = await _refreshTokenService.GenerateRefreshTokenAsync(user);  

                sw.Stop();
                _logger.LogInformation("User {Email} logged in successfully. Duration: {Elapsed}ms", user.Email, sw.ElapsedMilliseconds);

                return Ok(new
                {
                    success = true,
                    message = "Đăng nhập thành công.",
                    token = accessToken,
                    refreshToken = refreshToken.Token,
                    expiresIn = 3600, // giây (1 giờ)
                    data = new
                    {
                        user.UserId,
                        user.Email,
                        user.FullName,
                        user.Role
                    }
                });
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError(ex, "Unexpected error during login for {Email} after {Elapsed}ms", model.Email, sw.ElapsedMilliseconds);
                return StatusCode(500, new { success = false, message = ex.Message, stackTrace = ex.StackTrace });
            }
        }
    }
}
