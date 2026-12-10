using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using UserManagementAPI.Helpers;

namespace UserManagementAPI.Resources
{
    /// <summary>
    /// Login request body for <c>POST /api/v1/auth/login</c>.
    /// Uses <c>userName</c> (not user-record <c>loginName</c>); see docs/api-resources.md.
    /// </summary>
    public class Credentials
    {
        /// <summary>Maximum allowed length for <see cref="UserName"/> and <see cref="Password"/> on login requests.</summary>
        public const int MaxFieldLength = 256;

        /// <summary>
        /// Login name for <c>POST /api/v1/auth/login</c>. In this sample only
        /// <see cref="UserManagementAPI.Services.AuthService.DevUserName"/> is accepted by
        /// <see cref="UserManagementAPI.Services.AuthService.Login(UserManagementAPI.Resources.Credentials)"/>.
        /// </summary>
        [JsonProperty("userName")]
        [Required]
        [MinLength(1)]
        [MaxLength(MaxFieldLength)]
        [NotWhiteSpace]
        public string UserName { get; set; }

        /// <summary>
        /// Login password. In this sample only
        /// <see cref="UserManagementAPI.Services.AuthService.DevPassword"/> matches
        /// <see cref="UserManagementAPI.Services.AuthService.DevUserName"/> in
        /// <see cref="UserManagementAPI.Services.AuthService.Login(UserManagementAPI.Resources.Credentials)"/>.
        /// </summary>
        [JsonProperty("password")]
        [Required]
        [MinLength(1)]
        [MaxLength(MaxFieldLength)]
        [NotWhiteSpace]
        public string Password { get; set; }
    }
}
