using System;
using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.Helpers
{
    /// <summary>
    /// Rejects strings that are empty or contain only whitespace. Use alongside <see cref="RequiredAttribute"/>
    /// so null is still handled by <c>[Required]</c> and whitespace-only values return validation errors.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class NotWhiteSpaceAttribute : ValidationAttribute
    {
        public NotWhiteSpaceAttribute()
        {
            ErrorMessage = "The {0} field cannot be empty or whitespace.";
        }

        /// <inheritdoc />
        /// <remarks>
        /// Returns <see langword="true"/> for <see langword="null"/> so <see cref="RequiredAttribute"/> owns null checks.
        /// Non-string values fail validation.
        /// </remarks>
        public override bool IsValid(object value)
        {
            if (value == null)
            {
                return true;
            }

            return value is string s && !string.IsNullOrWhiteSpace(s);
        }
    }
}