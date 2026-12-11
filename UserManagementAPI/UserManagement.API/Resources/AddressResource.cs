using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using UserManagementAPI.Helpers;

namespace UserManagementAPI.Resources
{
    /// <summary>
    /// Nested postal address on <see cref="UserResource"/>.
    /// Persisted as a separate <c>Addresses</c> table row linked by <c>Users.AddressId</c>.
    /// </summary>
    public class AddressResource
    {
        /// <summary>
        /// Database-assigned identifier. Omit on create; include when updating an existing address.
        /// </summary>
        [JsonProperty("id")]
        public int Id { get; set; }

        /// <summary>Maximum allowed length for <see cref="City"/>.</summary>
        public const int MaxCityLength = 100;

        /// <summary>City or locality name.</summary>
        [JsonProperty("city")]
        [MaxLength(MaxCityLength)]
        [NotWhiteSpace]
        public string City { get; set; }

        /// <summary>Maximum allowed length for <see cref="Country"/> (code or full name).</summary>
        public const int MaxCountryLength = 100;

        /// <summary>Address country (may differ from the user-level <see cref="UserResource.Country"/>).</summary>
        [JsonProperty("country")]
        [MaxLength(MaxCountryLength)]
        [NotWhiteSpace]
        public string Country { get; set; }

        /// <summary>Maximum allowed length for <see cref="PostalCode"/>.</summary>
        public const int MaxPostalCodeLength = 20;

        /// <summary>Postal or ZIP code.</summary>
        [JsonProperty("postalCode")]
        [MaxLength(MaxPostalCodeLength)]
        [NotWhiteSpace]
        public string PostalCode { get; set; }

        /// <summary>Maximum allowed length for <see cref="State"/>.</summary>
        public const int MaxStateLength = 100;

        /// <summary>State, province, or region.</summary>
        [JsonProperty("state")]
        [MaxLength(MaxStateLength)]
        [NotWhiteSpace]
        public string State { get; set; }

        /// <summary>Maximum allowed length for <see cref="StreetName"/>.</summary>
        public const int MaxStreetNameLength = 200;

        /// <summary>Street name without the building number.</summary>
        [JsonProperty("streetName")]
        [MaxLength(MaxStreetNameLength)]
        [NotWhiteSpace]
        public string StreetName { get; set; }

        /// <summary>Maximum allowed length for <see cref="StreetNumber"/>.</summary>
        public const int MaxStreetNumberLength = 50;

        /// <summary>Building or street number.</summary>
        [JsonProperty("streetNumber")]
        [MaxLength(MaxStreetNumberLength)]
        [NotWhiteSpace]
        public string StreetNumber { get; set; }
    }
}
