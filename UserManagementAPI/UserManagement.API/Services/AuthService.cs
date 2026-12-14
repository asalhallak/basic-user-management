using System;
using UserManagementAPI.Helpers;
using UserManagementAPI.Resources;

namespace UserManagementAPI.Services
{
    /// <summary>
    /// Development-only authentication that issues JWTs for hardcoded credentials.
    /// Login is not backed by database users; see docs/api-services.md and SECURITY.md.
    /// </summary>
    public class AuthService
    {
        /// <summary>Development-only login name accepted by <see cref="Login"/>.</summary>
        /// <remarks>
        /// Keep aligned with <c>AUTH_USER</c> in <c>scripts/defaults.sh</c> and <c>@userName</c> in
        /// <c>docs/api-examples.http</c> so smoke scripts and REST Client examples stay in sync with the API.
        /// </remarks>
        public const string DevUserName = "admin";

        /// <summary>Development-only password accepted by <see cref="Login"/>.</summary>
        /// <remarks>
        /// Keep aligned with <c>AUTH_PASSWORD</c> in <c>scripts/defaults.sh</c> and <c>@password</c> in
        /// <c>docs/api-examples.http</c>.
        /// </remarks>
        public const string DevPassword = "123456789";

        private readonly JwtHelper _jwt;

        /// <summary>
        /// Creates the service with JWT signing support.
        /// </summary>
        /// <param name="jwt">Helper that signs bearer tokens from validated login claims.</param>
        public AuthService(JwtHelper jwt)
        {
            _jwt = jwt;
        }

        /// <summary>
        /// Validates credentials and returns a signed JWT on success.
        /// Only <see cref="DevUserName"/> / <see cref="DevPassword"/> are accepted in this sample.
        /// </summary>
        /// <param name="user">Login payload from POST /api/v1/auth/login.</param>
        /// <returns><see cref="Claims"/> with a token when credentials match; otherwise <see langword="null"/>.</returns>
        public Claims Login(Credentials user)
        {
            if (string.Equals(user?.UserName, DevUserName, StringComparison.Ordinal)
                && string.Equals(user?.Password, DevPassword, StringComparison.Ordinal))
            {
                var claims = new Claims {UserName = user.UserName};
                claims.Token = _jwt.GenerateToken(claims);
                return claims;
            }
            return null;
        }
    }
}