using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using UserManagementAPI.Resources;

namespace UserManagementAPI.Helpers
{
    /// <summary>
    /// Signs JWT bearer tokens using the <c>JwtSecret</c> value from configuration.
    /// Lifetime defaults to seven days and can be overridden with <c>JwtExpirationDays</c>.
    /// </summary>
    public class JwtHelper
    {
        private const int DefaultExpirationDays = 7;

        private readonly IConfiguration _configuration;

        /// <summary>
        /// Creates the helper using application configuration for signing key and token lifetime.
        /// </summary>
        /// <param name="configuration">Provides <c>JwtSecret</c> and optional <c>JwtExpirationDays</c>.</param>
        public JwtHelper(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        /// <summary>
        /// Creates a signed JWT with a <see cref="ClaimTypes.Name"/> claim for the given user.
        /// </summary>
        /// <param name="user">Claims payload containing the authenticated user name.</param>
        /// <returns>Compact JWT string suitable for <c>Authorization: Bearer</c> headers.</returns>
        public string GenerateToken(Claims user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_configuration["JwtSecret"]);
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new Claim[]
                {
                    new Claim(ClaimTypes.Name, user.UserName)
                }),
                Expires = DateTime.UtcNow.AddDays(GetExpirationDays()),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            };
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        private int GetExpirationDays()
        {
            var configured = _configuration["JwtExpirationDays"];
            if (int.TryParse(configured, out var days) && days > 0)
            {
                return days;
            }

            return DefaultExpirationDays;
        }
    }
}