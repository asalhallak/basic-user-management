using System;
using System.IO;
using System.Text.RegularExpressions;
using UserManagementAPI.Helpers;
using Xunit;

namespace UserManagementAPI.Tests
{
    /// <summary>
    /// Guards alignment between API health liveness strings and shell script defaults.
    /// </summary>
    public class HealthLivenessSyncTests
    {
        [Fact]
        public void DefaultsSh_HealthBodies_MatchHealthLivenessHelper()
        {
            var repoRoot = FindRepositoryRoot();
            var defaultsPath = Path.Combine(repoRoot, "scripts", "defaults.sh");
            Assert.True(File.Exists(defaultsPath), $"Expected {defaultsPath} to exist.");

            var content = File.ReadAllText(defaultsPath);
            Assert.Equal(
                HealthLiveness.HealthyBody,
                ReadDefaultsShAssignment(content, "HEALTH_LIVENESS_HEALTHY_BODY"));
            Assert.Equal(
                HealthLiveness.UnhealthyBody,
                ReadDefaultsShAssignment(content, "HEALTH_LIVENESS_UNHEALTHY_BODY"));
            Assert.Equal(
                HealthLiveness.ContentType,
                ReadDefaultsShAssignment(content, "HEALTH_LIVENESS_CONTENT_TYPE"));
        }

        [Fact]
        public void EnvironmentVariables_HealthLivenessRows_MatchHealthLivenessHelper()
        {
            var repoRoot = FindRepositoryRoot();
            var envVarsPath = Path.Combine(repoRoot, "docs", "environment-variables.md");
            Assert.True(File.Exists(envVarsPath), $"Expected {envVarsPath} to exist.");

            var content = File.ReadAllText(envVarsPath);
            Assert.Contains(
                $"| `HEALTH_LIVENESS_HEALTHY_BODY` | `{HealthLiveness.HealthyBody}` |",
                content);
            Assert.Contains(
                $"| `HEALTH_LIVENESS_UNHEALTHY_BODY` | `{HealthLiveness.UnhealthyBody}` |",
                content);
            Assert.Contains(
                $"| `HEALTH_LIVENESS_CONTENT_TYPE` | `{HealthLiveness.ContentType}` |",
                content);
        }

        [Fact]
        public void Glossary_HealthLivenessRows_MatchHealthLivenessHelper()
        {
            var repoRoot = FindRepositoryRoot();
            var glossaryPath = Path.Combine(repoRoot, "docs", "glossary.md");
            Assert.True(File.Exists(glossaryPath), $"Expected {glossaryPath} to exist.");

            var content = File.ReadAllText(glossaryPath);
            Assert.Contains($"plain-text `{HealthLiveness.HealthyBody}`", content);
            Assert.Contains($"body `{HealthLiveness.UnhealthyBody}`", content);
            Assert.Contains("HEALTH_LIVENESS_HEALTHY_BODY", content);
            Assert.Contains("HEALTH_LIVENESS_UNHEALTHY_BODY", content);
            Assert.Contains("HEALTH_LIVENESS_CONTENT_TYPE", content);
            Assert.Contains("HealthLivenessSyncTests", content);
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