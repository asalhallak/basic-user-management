using System;
using System.IO;
using System.Text.RegularExpressions;
using UserManagementAPI.Services;
using Xunit;

namespace UserManagementAPI.Tests
{
    /// <summary>
    /// Guards the documented contract between API dev credentials, smoke-script defaults, and key docs.
    /// </summary>
    public class DevCredentialsSyncTests
    {
        [Fact]
        public void DefaultsSh_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var defaultsPath = Path.Combine(repoRoot, "scripts", "defaults.sh");
            Assert.True(File.Exists(defaultsPath), $"Expected {defaultsPath} to exist.");

            var content = File.ReadAllText(defaultsPath);
            var authUser = ReadDefaultsShAssignment(content, "AUTH_USER");
            var authPassword = ReadDefaultsShAssignment(content, "AUTH_PASSWORD");

            Assert.Equal(AuthService.DevUserName, authUser);
            Assert.Equal(AuthService.DevPassword, authPassword);
        }

        [Fact]
        public void Readme_DefaultLoginTable_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var readmePath = Path.Combine(repoRoot, "README.md");
            var content = File.ReadAllText(readmePath);

            Assert.Contains($"| Username | `{AuthService.DevUserName}` |", content);
            Assert.Contains($"| Password | `{AuthService.DevPassword}` |", content);
        }

        [Fact]
        public void QuickStart_DefaultLoginTable_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var quickStartPath = Path.Combine(repoRoot, "docs", "quick-start.md");
            Assert.True(File.Exists(quickStartPath), $"Expected {quickStartPath} to exist.");

            var content = File.ReadAllText(quickStartPath);
            Assert.Contains($"| Username | `{AuthService.DevUserName}` |", content);
            Assert.Contains($"| Password | `{AuthService.DevPassword}` |", content);
        }

        [Fact]
        public void Onboarding_InlineDevLogin_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var onboardingPath = Path.Combine(repoRoot, "docs", "onboarding.md");
            Assert.True(File.Exists(onboardingPath), $"Expected {onboardingPath} to exist.");

            AssertInlineDevLoginSentence(File.ReadAllText(onboardingPath));
        }

        [Fact]
        public void Day2Workflows_InlineDevLogin_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var day2Path = Path.Combine(repoRoot, "docs", "day-2-workflows.md");
            Assert.True(File.Exists(day2Path), $"Expected {day2Path} to exist.");

            AssertInlineDevLoginSentence(File.ReadAllText(day2Path));
        }

        [Fact]
        public void Faq_InlineDevCredentials_MatchAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var faqPath = Path.Combine(repoRoot, "docs", "faq.md");
            Assert.True(File.Exists(faqPath), $"Expected {faqPath} to exist.");

            var content = File.ReadAllText(faqPath);
            var inlinePair = $"(`{AuthService.DevUserName}` / `{AuthService.DevPassword}`)";
            Assert.Contains(inlinePair, content);
        }

        [Fact]
        public void ApiExamplesHttp_RestClientVariables_MatchAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var httpExamplesPath = Path.Combine(repoRoot, "docs", "api-examples.http");
            Assert.True(File.Exists(httpExamplesPath), $"Expected {httpExamplesPath} to exist.");

            var content = File.ReadAllText(httpExamplesPath);
            Assert.Contains($"@userName = {AuthService.DevUserName}", content);
            Assert.Contains($"@password = {AuthService.DevPassword}", content);
        }

        [Fact]
        public void EnvironmentVariables_ShellAndHardcodedTables_MatchAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var envVarsPath = Path.Combine(repoRoot, "docs", "environment-variables.md");
            Assert.True(File.Exists(envVarsPath), $"Expected {envVarsPath} to exist.");

            var content = File.ReadAllText(envVarsPath);
            Assert.Contains($"| `AUTH_USER` | `{AuthService.DevUserName}` |", content);
            Assert.Contains($"| `AUTH_PASSWORD` | `{AuthService.DevPassword}` |", content);
            Assert.Contains(
                $"| Login | `AuthService.cs` | `{AuthService.DevUserName}` / `{AuthService.DevPassword}` |",
                content);
        }

        [Fact]
        public void ManualTesting_UiWalkthroughLoginRow_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var manualTestingPath = Path.Combine(repoRoot, "docs", "manual-testing.md");
            Assert.True(File.Exists(manualTestingPath), $"Expected {manualTestingPath} to exist.");

            var content = File.ReadAllText(manualTestingPath);
            Assert.Contains(
                $"| 2 | Sign in with `{AuthService.DevUserName}` / `{AuthService.DevPassword}` |",
                content);
        }

        [Fact]
        public void Glossary_LoginCredentialsRow_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var glossaryPath = Path.Combine(repoRoot, "docs", "glossary.md");
            Assert.True(File.Exists(glossaryPath), $"Expected {glossaryPath} to exist.");

            var content = File.ReadAllText(glossaryPath);
            Assert.Contains(
                $"username/password (`{AuthService.DevUserName}` / `{AuthService.DevPassword}`)",
                content);
        }

        [Fact]
        public void FrontEndLoginRegister_DefaultDevCredentialsSentence_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var path = Path.Combine(repoRoot, "docs", "front-end-login-register.md");
            Assert.True(File.Exists(path), $"Expected {path} to exist.");

            var content = File.ReadAllText(path);
            Assert.Contains(
                $"The default dev credentials are `{AuthService.DevUserName}` / `{AuthService.DevPassword}` —",
                content);
        }

        [Fact]
        public void FrontEndLoginRegister_ManualTestingLoginStep_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var path = Path.Combine(repoRoot, "docs", "front-end-login-register.md");
            Assert.True(File.Exists(path), $"Expected {path} to exist.");

            var content = File.ReadAllText(path);
            Assert.Contains(
                $"Log in with `{AuthService.DevUserName}` / `{AuthService.DevPassword}` —",
                content);
        }

        [Fact]
        public void Scripts_DefaultCredentialsSentence_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var path = Path.Combine(repoRoot, "docs", "scripts.md");
            Assert.True(File.Exists(path), $"Expected {path} to exist.");

            var content = File.ReadAllText(path);
            Assert.Contains(
                $"Default credentials match the [default login](../README.md#default-login): `{AuthService.DevUserName}` / `{AuthService.DevPassword}`.",
                content);
        }

        [Fact]
        public void FrontEndUsers_ManualTestingLoginStep_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var path = Path.Combine(repoRoot, "docs", "front-end-users.md");
            Assert.True(File.Exists(path), $"Expected {path} to exist.");

            var content = File.ReadAllText(path);
            Assert.Contains(
                $"1. Log in with `{AuthService.DevUserName}` / `{AuthService.DevPassword}`.",
                content);
        }

        [Fact]
        public void ClientServerAuth_LoginRow_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var path = Path.Combine(repoRoot, "docs", "client-server-auth.md");
            Assert.True(File.Exists(path), $"Expected {path} to exist.");

            var content = File.ReadAllText(path);
            Assert.Contains(
                $"Hardcoded `{AuthService.DevUserName}` / `{AuthService.DevPassword}` in `AuthService`",
                content);
        }

        [Fact]
        public void DomainModel_LoginRow_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var path = Path.Combine(repoRoot, "docs", "domain-model.md");
            Assert.True(File.Exists(path), $"Expected {path} to exist.");

            var content = File.ReadAllText(path);
            Assert.Contains(
                $"Hardcoded in `AuthService` (`{AuthService.DevUserName}` / `{AuthService.DevPassword}`)",
                content);
        }

        [Fact]
        public void ApiJwtAuthentication_InlineDevCredentials_MatchAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var path = Path.Combine(repoRoot, "docs", "api-jwt-authentication.md");
            Assert.True(File.Exists(path), $"Expected {path} to exist.");

            var content = File.ReadAllText(path);
            Assert.Contains(
                $"(`{AuthService.DevUserName}` / `{AuthService.DevPassword}`).",
                content);
        }

        [Fact]
        public void TechnologyStack_LoginCredentialsRow_MatchesAuthServiceDevCredentials()
        {
            var repoRoot = FindRepositoryRoot();
            var path = Path.Combine(repoRoot, "docs", "technology-stack.md");
            Assert.True(File.Exists(path), $"Expected {path} to exist.");

            var content = File.ReadAllText(path);
            Assert.Contains(
                $"| Login credentials | Hardcoded `{AuthService.DevUserName}` / `{AuthService.DevPassword}` | `AuthService.cs` |",
                content);
        }

        private static void AssertInlineDevLoginSentence(string markdownContent)
        {
            Assert.Contains(
                $"with `{AuthService.DevUserName}` / `{AuthService.DevPassword}`.",
                markdownContent);
        }

        private static string ReadDefaultsShAssignment(string defaultsShContent, string variableName)
        {
            var pattern = $@": ""\$\{{{variableName}:=([^}}]*)\}}""";
            var match = Regex.Match(defaultsShContent, pattern);
            Assert.True(
                match.Success,
                $"Could not find ': \"${{{variableName}:=...}}\"' assignment in scripts/defaults.sh.");
            return match.Groups[1].Value;
        }

        private static string FindRepositoryRoot()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null)
            {
                var defaults = Path.Combine(dir.FullName, "scripts", "defaults.sh");
                var compose = Path.Combine(dir.FullName, "docker-compose.yml");
                if (File.Exists(defaults) && File.Exists(compose))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }

            throw new InvalidOperationException(
                "Could not locate repository root (expected scripts/defaults.sh and docker-compose.yml).");
        }
    }
}