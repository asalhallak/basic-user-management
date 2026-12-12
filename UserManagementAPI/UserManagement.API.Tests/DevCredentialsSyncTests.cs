using System;
using System.IO;
using System.Text.RegularExpressions;
using UserManagementAPI.Services;
using Xunit;

namespace UserManagementAPI.Tests
{
    /// <summary>
    /// Guards the documented contract between API dev credentials and smoke-script defaults.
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