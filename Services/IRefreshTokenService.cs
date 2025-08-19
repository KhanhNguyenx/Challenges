using Microsoft.EntityFrameworkCore;
using Challenges.Data;
using Challenges.Models;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Challenges.Services
{
    public interface IRefreshTokenService
    {
        Task<string> GenerateAccessTokenAsync(User account);
        Task<RefreshToken> GenerateRefreshTokenAsync(User account);
        Task<RefreshToken> GetRefreshTokenAsync(string token);
        Task<bool> RevokeRefreshTokenAsync(string token);
    }
    public class RefreshTokenService : IRefreshTokenService
    {
        private readonly SampleDBContext _dbContext;
        private readonly IConfiguration _configuration;

        public RefreshTokenService(SampleDBContext dbContext, IConfiguration configuration)
        {
            _dbContext = dbContext;
            _configuration = configuration;
        }

        public async Task<string> GenerateAccessTokenAsync(User account)
        {
            var claims = new List<Claim>
            {
                new Claim("Id", account.UserId.ToString()),
                new Claim(ClaimTypes.Name, account.FullName ?? ""),
                new Claim(JwtRegisteredClaimNames.Email, account.Email ?? ""),
                new Claim(ClaimTypes.Role, account.Role ?? "User"),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };
            var jwtSettings = _configuration.GetSection("Jwt");
            var secretKey = jwtSettings["Key"];
            var secretKeyBytes = Encoding.UTF8.GetBytes(secretKey);

            var lengthbyte = secretKeyBytes.Length;
            var securityKey = new SymmetricSecurityKey(secretKeyBytes);
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha512Signature);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(60),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token); 
        }

        public async Task<RefreshToken> GenerateRefreshTokenAsync(User account)
        {
            var refreshToken = new RefreshToken
            {
                Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
                Expires = DateTime.UtcNow.AddDays(7),
                Created = DateTime.UtcNow,
                UserId = account.UserId
            };

            _dbContext.RefreshTokens.Add(refreshToken);
            await _dbContext.SaveChangesAsync();

            return refreshToken;
        }

        // Get a refresh token by its value
        public async Task<RefreshToken> GetRefreshTokenAsync(string token)
        {
            return await _dbContext.RefreshTokens
                .Include(rt => rt.User)
                .ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(rt => rt.Token == token);
        }

        // Revoke a refresh token
        public async Task<bool> RevokeRefreshTokenAsync(string token)
        {
            var refreshToken = await GetRefreshTokenAsync(token);
            if (refreshToken == null || refreshToken.IsExpired)
            {
                return false;
            }

            refreshToken.Revoked = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();
            return true;
        }

    }
}
