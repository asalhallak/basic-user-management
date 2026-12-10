using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using UserManagementAPI.Helpers;

namespace UserManagementAPI.Resources
{
    /// <summary>
    /// Request and response shape for all <c>/api/v1/users</c> endpoints.
    /// Serialized with explicit <see cref="JsonPropertyAttribute"/> names (camelCase JSON).
    /// </summary>
    public class UserResource : IValidatableObject
    {
        /// <summary>Database-assigned identifier. Set from the URL on update; omit on create.</summary>
        [JsonProperty("id")]
        public int Id { get; set; }

        /// <summary>
        /// Unique user-record identifier (not the login <c>userName</c> from <see cref="Credentials"/>).
        /// </summary>
        [JsonProperty("loginName")]
        [Required]
        [MinLength(1)]
        [MaxLength(450)]
        [NotWhiteSpace]
        public string LoginName { get; set; }

        /// <summary>Human-readable display name shown in the UI.</summary>
        [JsonProperty("displayName")]
        [Required]
        [MinLength(1)]
        [MaxLength(500)]
        [NotWhiteSpace]
        public string DisplayName { get; set; }

        /// <summary>Date of birth in ISO 8601 format.</summary>
        [JsonProperty("dateOfBirth")]
        public DateTime DateOfBirth { get; set; }

        /// <summary>Maximum allowed length for <see cref="Country"/> (code or full name).</summary>
        public const int MaxCountryLength = 100;

        /// <summary>User-level country code or name (separate from nested address country).</summary>
        [JsonProperty("country")]
        [MaxLength(MaxCountryLength)]
        [NotWhiteSpace]
        public string Country { get; set; }

        /// <summary>Optional nested postal address; persisted as a related <see cref="AddressResource"/> row.</summary>
        [JsonProperty("address")]
        public AddressResource Address { get; set; }

        /// <summary>Whether the user record is active.</summary>
        [JsonProperty("isActive")]
        public bool IsActive { get; set; }

        /// <summary>Salary amount stored as a float; must be zero or greater when sent.</summary>
        [JsonProperty("salary")]
        [Range(0, double.MaxValue)]
        public float Salary { get; set; }

        /// <summary>Optional profile picture URL; may be null or omitted.</summary>
        [JsonProperty("profilePictureUrl")]
        [MaxLength(2048)]
        [NotWhiteSpace]
        public string ProfilePictureUrl { get; set; }

        /// <inheritdoc />
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Address == null)
            {
                yield break;
            }

            var results = new List<ValidationResult>();
            Validator.TryValidateObject(Address, new ValidationContext(Address), results, validateAllProperties: true);
            foreach (var result in results)
            {
                var members = result.MemberNames.Select(name => $"{nameof(Address)}.{name}");
                yield return new ValidationResult(result.ErrorMessage, members);
            }
        }
    }
}
