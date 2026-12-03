using System.ComponentModel.DataAnnotations;
using UserManagementAPI.Helpers;
using Xunit;

namespace UserManagementAPI.Tests
{
    public class NotWhiteSpaceAttributeTests
    {
        private readonly NotWhiteSpaceAttribute _attribute = new NotWhiteSpaceAttribute();

        [Fact]
        public void IsValid_Null_ReturnsTrueSoRequiredCanHandleMissingValue()
        {
            Assert.True(_attribute.IsValid(null));
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("   ")]
        [InlineData("\t")]
        [InlineData("\n")]
        public void IsValid_EmptyOrWhitespaceString_ReturnsFalse(string value)
        {
            Assert.False(_attribute.IsValid(value));
        }

        [Theory]
        [InlineData("admin")]
        [InlineData(" Jane ")]
        public void IsValid_NonWhitespaceString_ReturnsTrue(string value)
        {
            Assert.True(_attribute.IsValid(value));
        }

        [Fact]
        public void IsValid_NonStringValue_ReturnsFalse()
        {
            Assert.False(_attribute.IsValid(42));
        }

        [Fact]
        public void ErrorMessage_UsesFriendlyTemplate()
        {
            Assert.Equal("The {0} field cannot be empty or whitespace.", _attribute.ErrorMessage);
        }
    }
}
