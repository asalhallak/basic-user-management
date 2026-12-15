using System;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Mvc.Testing;
using Newtonsoft.Json;
using UserManagementAPI.Helpers;
using UserManagementAPI.Resources;
using UserManagementAPI.Services;
using Xunit;

namespace UserManagementAPI.Tests
{
    public class ApiIntegrationTests : IClassFixture<ApiWebApplicationFactory>
    {
        private readonly ApiWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public ApiIntegrationTests(ApiWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        }

        [Fact]
        public async Task Health_ReturnsOkWithoutAuthentication()
        {
            var response = await _client.GetAsync("/health");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(HealthLiveness.ContentType, response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Equal(HealthLiveness.HealthyBody, body);
        }

        [Fact]
        public async Task GetUsers_WithoutToken_ReturnsUnauthorized()
        {
            var response = await _client.GetAsync("/api/v1/users");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUserById_WithoutToken_ReturnsUnauthorized()
        {
            var response = await _client.GetAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WithoutToken_ReturnsUnauthorized()
        {
            var response = await PostJsonAsync("/api/v1/users", new UserResource
            {
                LoginName = "no-auth",
                DisplayName = "No Auth"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_WithoutToken_ReturnsUnauthorized()
        {
            var response = await _client.DeleteAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WithoutToken_ReturnsUnauthorized()
        {
            var response = await PutJsonAsync(_client, "/api/v1/users/1", new UserResource
            {
                LoginName = "no-auth",
                DisplayName = "No Auth Update"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUsers_WithInvalidBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("invalid-token");

            var response = await authedClient.GetAsync("/api/v1/users");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUsers_WithEmptyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("");

            var response = await authedClient.GetAsync("/api/v1/users");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUsers_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("   ");

            var response = await authedClient.GetAsync("/api/v1/users");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUsers_WithExpiredBearerToken_ReturnsUnauthorized()
        {
            var expiredToken = CreateExpiredToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(expiredToken);

            var response = await authedClient.GetAsync("/api/v1/users");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUsers_WithWrongSecretBearerToken_ReturnsUnauthorized()
        {
            var forgedToken = CreateWrongSecretToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(forgedToken);

            var response = await authedClient.GetAsync("/api/v1/users");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUserById_WithInvalidBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("invalid-token");

            var response = await authedClient.GetAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUserById_WithEmptyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("");

            var response = await authedClient.GetAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUserById_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("   ");

            var response = await authedClient.GetAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUserById_WithBasicAuthorizationScheme_ReturnsUnauthorized()
        {
            using var client = CreateBasicAuthClient();

            var response = await client.GetAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUserById_WithExpiredBearerToken_ReturnsUnauthorized()
        {
            var expiredToken = CreateExpiredToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(expiredToken);

            var response = await authedClient.GetAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WithInvalidBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("invalid-token");

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "invalid-jwt-create",
                DisplayName = "Invalid JWT Create"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WithInvalidBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("invalid-token");

            var response = await PutJsonAsync(authedClient, "/api/v1/users/1", new UserResource
            {
                LoginName = "invalid-jwt-update",
                DisplayName = "Invalid JWT Update"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_WithInvalidBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("invalid-token");

            var response = await authedClient.DeleteAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WithEmptyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("");

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "empty-jwt-create",
                DisplayName = "Empty JWT Create"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WithEmptyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("");

            var response = await PutJsonAsync(authedClient, "/api/v1/users/1", new UserResource
            {
                LoginName = "empty-jwt-update",
                DisplayName = "Empty JWT Update"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_WithEmptyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("");

            var response = await authedClient.DeleteAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("   ");

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "whitespace-jwt-create",
                DisplayName = "Whitespace JWT Create"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("   ");

            var response = await PutJsonAsync(authedClient, "/api/v1/users/1", new UserResource
            {
                LoginName = "whitespace-jwt-update",
                DisplayName = "Whitespace JWT Update"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized()
        {
            using var authedClient = CreateAuthedClient("   ");

            var response = await authedClient.DeleteAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WithBasicAuthorizationScheme_ReturnsUnauthorized()
        {
            using var client = CreateBasicAuthClient();

            var response = await PostJsonAsync(client, "/api/v1/users", new UserResource
            {
                LoginName = "basic-auth-create",
                DisplayName = "Basic Auth Create"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WithBasicAuthorizationScheme_ReturnsUnauthorized()
        {
            using var client = CreateBasicAuthClient();

            var response = await PutJsonAsync(client, "/api/v1/users/1", new UserResource
            {
                LoginName = "basic-auth-update",
                DisplayName = "Basic Auth Update"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_WithBasicAuthorizationScheme_ReturnsUnauthorized()
        {
            using var client = CreateBasicAuthClient();

            var response = await client.DeleteAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WithExpiredBearerToken_ReturnsUnauthorized()
        {
            var expiredToken = CreateExpiredToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(expiredToken);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "expired-jwt-create",
                DisplayName = "Expired JWT Create"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WithExpiredBearerToken_ReturnsUnauthorized()
        {
            var expiredToken = CreateExpiredToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(expiredToken);

            var response = await PutJsonAsync(authedClient, "/api/v1/users/1", new UserResource
            {
                LoginName = "expired-jwt-update",
                DisplayName = "Expired JWT Update"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_WithExpiredBearerToken_ReturnsUnauthorized()
        {
            var expiredToken = CreateExpiredToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(expiredToken);

            var response = await authedClient.DeleteAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUserById_WithWrongSecretBearerToken_ReturnsUnauthorized()
        {
            var forgedToken = CreateWrongSecretToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(forgedToken);

            var response = await authedClient.GetAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WithWrongSecretBearerToken_ReturnsUnauthorized()
        {
            var forgedToken = CreateWrongSecretToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(forgedToken);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "wrong-secret-jwt-create",
                DisplayName = "Wrong Secret JWT Create"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WithWrongSecretBearerToken_ReturnsUnauthorized()
        {
            var forgedToken = CreateWrongSecretToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(forgedToken);

            var response = await PutJsonAsync(authedClient, "/api/v1/users/1", new UserResource
            {
                LoginName = "wrong-secret-jwt-update",
                DisplayName = "Wrong Secret JWT Update"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_WithWrongSecretBearerToken_ReturnsUnauthorized()
        {
            var forgedToken = CreateWrongSecretToken(AuthService.DevUserName);
            using var authedClient = CreateAuthedClient(forgedToken);

            var response = await authedClient.DeleteAsync("/api/v1/users/1");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUsers_WithBasicAuthorizationScheme_ReturnsUnauthorized()
        {
            using var client = CreateBasicAuthClient();

            var response = await client.GetAsync("/api/v1/users");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Login_ValidCredentials_ReturnsToken()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = AuthService.DevUserName,
                Password = AuthService.DevPassword
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var claims = await ReadJsonAsync<Claims>(response);
            Assert.Equal(AuthService.DevUserName, claims.UserName);
            Assert.False(string.IsNullOrWhiteSpace(claims.Token));
        }

        [Fact]
        public async Task Login_InvalidCredentials_ReturnsUnauthorized()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = AuthService.DevUserName,
                Password = "wrong"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Login_InvalidUserName_ReturnsUnauthorized()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = "not-admin",
                Password = AuthService.DevPassword
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Login_EmptyUserName_ReturnsBadRequest()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = "",
                Password = AuthService.DevPassword
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Login_EmptyPassword_ReturnsBadRequest()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = AuthService.DevUserName,
                Password = ""
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Login_WhitespaceOnlyUserName_ReturnsBadRequest()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = "   ",
                Password = AuthService.DevPassword
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Login_WhitespaceOnlyPassword_ReturnsBadRequest()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = AuthService.DevUserName,
                Password = "   "
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Login_UserNameTooLong_ReturnsBadRequest()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = new string('a', Credentials.MaxFieldLength + 1),
                Password = AuthService.DevPassword
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Login_PasswordTooLong_ReturnsBadRequest()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = AuthService.DevUserName,
                Password = new string('x', Credentials.MaxFieldLength + 1)
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Login_MissingPasswordField_ReturnsBadRequest()
        {
            var content = new StringContent(
                $"{{\"userName\":\"{AuthService.DevUserName}\"}}",
                Encoding.UTF8,
                "application/json");
            var response = await _client.PostAsync("/api/v1/auth/login", content);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Login_MissingUserNameField_ReturnsBadRequest()
        {
            var content = new StringContent(
                $"{{\"password\":\"{AuthService.DevPassword}\"}}",
                Encoding.UTF8,
                "application/json");
            var response = await _client.PostAsync("/api/v1/auth/login", content);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_EmptyLoginName_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "",
                DisplayName = "No Login Name"
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_EmptyDisplayName_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "valid-login",
                DisplayName = ""
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WhitespaceOnlyLoginName_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "  ",
                DisplayName = "Whitespace Login Name"
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WhitespaceOnlyDisplayName_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "whitespace-displayname",
                DisplayName = "\t"
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_LoginNameTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = new string('a', 451),
                DisplayName = "Login Name Too Long"
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_DisplayNameTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "display-name-too-long",
                DisplayName = new string('d', 501)
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_ProfilePictureUrlTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "profile-picture-url-too-long",
                DisplayName = "Profile Picture URL Too Long",
                ProfilePictureUrl = "https://example.com/" + new string('p', 2048)
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_NegativeSalary_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "negative-salary",
                DisplayName = "Negative Salary",
                Salary = -1
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WhitespaceOnlyCountry_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "whitespace-country",
                DisplayName = "Whitespace Country",
                Country = "   "
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_CountryTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "country-too-long",
                DisplayName = "Country Too Long",
                Country = new string('c', UserResource.MaxCountryLength + 1)
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_AddressCountryTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "address-country-too-long",
                DisplayName = "Address Country Too Long",
                Address = new AddressResource
                {
                    Country = new string('n', AddressResource.MaxCountryLength + 1)
                }
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WhitespaceOnlyAddressCity_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "whitespace-address-city",
                DisplayName = "Whitespace Address City",
                Address = new AddressResource
                {
                    City = "\t"
                }
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_AddressCityTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "address-city-too-long",
                DisplayName = "Address City Too Long",
                Address = new AddressResource
                {
                    City = new string('x', AddressResource.MaxCityLength + 1)
                }
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_MissingDisplayNameField_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var content = new StringContent(
                "{\"loginName\":\"missing-display-name-field\"}",
                Encoding.UTF8,
                "application/json");
            var response = await authedClient.PostAsync("/api/v1/users", content);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_MissingLoginNameField_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var content = new StringContent(
                "{\"displayName\":\"Missing Login Name Field\"}",
                Encoding.UTF8,
                "application/json");
            var response = await authedClient.PostAsync("/api/v1/users", content);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_LoginNameTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-long-loginname",
                DisplayName = "Update Long Login Name"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var updateResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{created.Id}", new UserResource
            {
                LoginName = new string('b', 451),
                DisplayName = "Update Long Login Name"
            });

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_DisplayNameTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-long-displayname",
                DisplayName = "Update Long Display Name"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var updateResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{created.Id}", new UserResource
            {
                LoginName = "update-long-displayname",
                DisplayName = new string('e', 501)
            });

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_ProfilePictureUrlTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-long-profile-url",
                DisplayName = "Update Long Profile URL"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var updateResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{created.Id}", new UserResource
            {
                LoginName = "update-long-profile-url",
                DisplayName = "Update Long Profile URL",
                ProfilePictureUrl = "https://example.com/" + new string('q', 2048)
            });

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_CountryTooLong_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-long-country",
                DisplayName = "Update Long Country"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var updateResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{created.Id}", new UserResource
            {
                LoginName = "update-long-country",
                DisplayName = "Update Long Country",
                Country = new string('f', UserResource.MaxCountryLength + 1)
            });

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_EmptyLoginName_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-empty-loginname",
                DisplayName = "Update Empty Login Name"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var updateResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{created.Id}", new UserResource
            {
                LoginName = "",
                DisplayName = "Still Has Display Name"
            });

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_EmptyDisplayName_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-empty-displayname",
                DisplayName = "Update Empty Display Name"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var updateResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{created.Id}", new UserResource
            {
                LoginName = "update-empty-displayname",
                DisplayName = ""
            });

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WhitespaceOnlyLoginName_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-whitespace-loginname",
                DisplayName = "Update Whitespace Login Name"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var updateResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{created.Id}", new UserResource
            {
                LoginName = " ",
                DisplayName = "Still Has Display Name"
            });

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WhitespaceOnlyDisplayName_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-whitespace-displayname",
                DisplayName = "Update Whitespace Display Name"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var updateResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{created.Id}", new UserResource
            {
                LoginName = "update-whitespace-displayname",
                DisplayName = "  "
            });

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_MissingDisplayNameField_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-missing-displayname-field",
                DisplayName = "Update Missing Display Name Field"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var content = new StringContent(
                "{\"loginName\":\"update-missing-displayname-field\"}",
                Encoding.UTF8,
                "application/json");
            var updateResponse = await authedClient.PutAsync($"/api/v1/users/{created.Id}", content);

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_MissingLoginNameField_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-missing-loginname-field",
                DisplayName = "Update Missing Login Name Field"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var content = new StringContent(
                "{\"displayName\":\"Only Display Name On Update\"}",
                Encoding.UTF8,
                "application/json");
            var updateResponse = await authedClient.PutAsync($"/api/v1/users/{created.Id}", content);

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_NegativeSalary_ReturnsBadRequest()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "update-negative-salary",
                DisplayName = "Update Negative Salary",
                Salary = 100
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
            var created = await ReadJsonAsync<UserResource>(createResponse);

            var updateResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{created.Id}", new UserResource
            {
                LoginName = "update-negative-salary",
                DisplayName = "Update Negative Salary",
                Salary = -1
            });

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_DuplicateLoginName_ReturnsConflict()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var firstResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "dup-update-first",
                DisplayName = "Duplicate Update First"
            });
            Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

            var secondResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "dup-update-second",
                DisplayName = "Duplicate Update Second"
            });
            Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
            var second = await ReadJsonAsync<UserResource>(secondResponse);

            var conflictResponse = await PutJsonAsync(authedClient, $"/api/v1/users/{second.Id}", new UserResource
            {
                LoginName = "dup-update-first",
                DisplayName = "Tries To Steal Login Name"
            });

            Assert.Equal(HttpStatusCode.Conflict, conflictResponse.StatusCode);
        }

        [Fact]
        public async Task GetUserById_NotFound_ReturnsNotFound()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await authedClient.GetAsync("/api/v1/users/99999");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_NotFound_ReturnsNotFound()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await PutJsonAsync(authedClient, "/api/v1/users/99999", new UserResource
            {
                LoginName = "missing-user-update",
                DisplayName = "Missing User Update"
            });

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_NotFound_ReturnsNotFound()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var response = await authedClient.DeleteAsync("/api/v1/users/99999");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task UsersCrud_EndToEnd_ReturnsExpectedStatusCodes()
        {
            var token = await LoginAndGetTokenAsync();
            using var authedClient = CreateAuthedClient(token);

            var createResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "integration-user",
                DisplayName = "Integration User"
            });
            Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

            var created = await ReadJsonAsync<UserResource>(createResponse);
            Assert.Equal("integration-user", created.LoginName);
            Assert.True(created.Id > 0);

            var getResponse = await authedClient.GetAsync($"/api/v1/users/{created.Id}");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            var missingResponse = await authedClient.GetAsync("/api/v1/users/99999");
            Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);

            var duplicateResponse = await PostJsonAsync(authedClient, "/api/v1/users", new UserResource
            {
                LoginName = "integration-user",
                DisplayName = "Duplicate User"
            });
            Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

            var deleteResponse = await authedClient.DeleteAsync($"/api/v1/users/{created.Id}");
            Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

            var deletedResponse = await authedClient.GetAsync($"/api/v1/users/{created.Id}");
            Assert.Equal(HttpStatusCode.NotFound, deletedResponse.StatusCode);
        }

        private async Task<string> LoginAndGetTokenAsync()
        {
            var response = await PostJsonAsync("/api/v1/auth/login", new Credentials
            {
                UserName = AuthService.DevUserName,
                Password = AuthService.DevPassword
            });
            response.EnsureSuccessStatusCode();
            var claims = await ReadJsonAsync<Claims>(response);
            return claims.Token;
        }

        private HttpClient CreateAuthedClient(string token)
        {
            var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        private HttpClient CreateBasicAuthClient()
        {
            var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
            var credential = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{AuthService.DevUserName}:{AuthService.DevPassword}"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credential);
            return client;
        }

        /// <summary>
        /// Builds a JWT that is already past its <c>exp</c> claim, signed with the same
        /// secret as <see cref="ApiWebApplicationFactory"/> so only expiry causes rejection.
        /// </summary>
        private static string CreateExpiredToken(string userName) =>
            CreateTokenWithSecret(
                userName,
                "integration-test-jwt-secret-key-min-32-chars",
                notBefore: DateTime.UtcNow.AddDays(-2),
                expires: DateTime.UtcNow.AddDays(-1));

        private static string CreateWrongSecretToken(string userName) =>
            CreateTokenWithSecret(
                userName,
                "wrong-secret-not-used-by-api-min-32-chars!!");

        private static string CreateTokenWithSecret(
            string userName,
            string secret,
            DateTime? notBefore = null,
            DateTime? expires = null)
        {
            var key = Encoding.ASCII.GetBytes(secret);
            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.Name, userName)
                }),
                NotBefore = notBefore ?? DateTime.UtcNow,
                Expires = expires ?? DateTime.UtcNow.AddHours(1),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        private Task<HttpResponseMessage> PostJsonAsync<T>(string url, T payload) =>
            PostJsonAsync(_client, url, payload);

        private static Task<HttpResponseMessage> PostJsonAsync<T>(HttpClient client, string url, T payload)
        {
            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return client.PostAsync(url, content);
        }

        private static Task<HttpResponseMessage> PutJsonAsync<T>(HttpClient client, string url, T payload)
        {
            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return client.PutAsync(url, content);
        }

        private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
        {
            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<T>(json);
        }
    }
}
