using Challenges.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Challenges.Controller
{
    [Route("[action]/[controller]"), ApiController]
    public class RefreshTokenController : ControllerBase
    {
        private readonly IRefreshTokenService _refreshTokenService;
        public RefreshTokenController(IRefreshTokenService refreshTokenService)
        {
            _refreshTokenService = refreshTokenService;
        }
        [HttpPost]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest model)
        {
            var refreshToken = await _refreshTokenService.GetRefreshTokenAsync(model.RefreshToken);

            if (refreshToken == null || !refreshToken.IsActive)
            {
                return Unauthorized(new { message = "Invalid or expired refresh token" });
            }

            var account = refreshToken.User;

            // Generate new access token
            var newAccessToken = await _refreshTokenService.GenerateAccessTokenAsync(account);

            // Optionally, revoke the old refresh token and generate a new one
            await _refreshTokenService.RevokeRefreshTokenAsync(model.RefreshToken);
            var newRefreshToken = await _refreshTokenService.GenerateRefreshTokenAsync(account);

            return Ok(new
            {
                accessToken = newAccessToken,
                refreshToken = newRefreshToken.Token
            });
        }
        public class RefreshTokenRequest
        {
            public string RefreshToken { get; set; }
        }
    }
}
