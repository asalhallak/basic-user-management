using System;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace UserManagementAPI.Tests
{
    /// <summary>
    /// Guards alignment between verify-stack.sh smoke steps and documented check counts.
    /// </summary>
    public class VerifyStackSyncTests
    {
        [Fact]
        public void VerifyStackSh_UsageSteps_MatchScriptsMdStepList()
        {
            var repoRoot = FindRepositoryRoot();
            var scriptPath = Path.Combine(repoRoot, "scripts", "verify-stack.sh");
            var scriptsMdPath = Path.Combine(repoRoot, "docs", "scripts.md");

            var scriptCount = CountNumberedStepsInVerifyStackUsage(File.ReadAllText(scriptPath));
            var docsCount = CountNumberedStepsInScriptsMdVerifySection(File.ReadAllText(scriptsMdPath));

            Assert.True(scriptCount > 0, "Expected numbered steps in verify-stack.sh --help usage.");
            Assert.True(docsCount > 0, "Expected numbered steps in docs/scripts.md verify-stack.sh section.");
            Assert.Equal(scriptCount, docsCount);
        }

        [Fact]
        public void ReadmeAndCiDocs_CheckCount_MatchesVerifyStackScript()
        {
            var repoRoot = FindRepositoryRoot();
            var scriptPath = Path.Combine(repoRoot, "scripts", "verify-stack.sh");
            var expectedCount = CountNumberedStepsInVerifyStackUsage(File.ReadAllText(scriptPath));

            var readme = File.ReadAllText(Path.Combine(repoRoot, "README.md"));
            var ciAndBuilds = File.ReadAllText(Path.Combine(repoRoot, "docs", "ci-and-builds.md"));

            Assert.Contains($"({expectedCount} checks", readme);
            Assert.Contains($"{expectedCount} checks", ciAndBuilds);
        }

        private static int CountNumberedStepsInVerifyStackUsage(string verifyStackShContent)
        {
            var usageStart = verifyStackShContent.IndexOf("usage()", StringComparison.Ordinal);
            Assert.True(usageStart >= 0, "Expected usage() in verify-stack.sh.");

            var eofMarker = "cat <<'EOF'";
            var usageBodyStart = verifyStackShContent.IndexOf(eofMarker, usageStart, StringComparison.Ordinal);
            Assert.True(usageBodyStart >= 0, "Expected usage heredoc in verify-stack.sh.");
            usageBodyStart = verifyStackShContent.IndexOf('\n', usageBodyStart) + 1;

            var usageBodyEnd = verifyStackShContent.IndexOf("EOF", usageBodyStart, StringComparison.Ordinal);
            Assert.True(usageBodyEnd > usageBodyStart, "Expected closing EOF in verify-stack.sh usage.");

            var usageBody = verifyStackShContent.Substring(usageBodyStart, usageBodyEnd - usageBodyStart);
            return CountNumberedListItems(usageBody);
        }

        private static int CountNumberedStepsInScriptsMdVerifySection(string scriptsMdContent)
        {
            const string sectionHeading = "## verify-stack.sh";
            var sectionStart = scriptsMdContent.IndexOf(sectionHeading, StringComparison.Ordinal);
            Assert.True(sectionStart >= 0, $"Expected {sectionHeading} in docs/scripts.md.");

            var section = scriptsMdContent.Substring(sectionStart);
            var sectionEnd = section.IndexOf("\n```bash", StringComparison.Ordinal);
            Assert.True(sectionEnd > 0, "Expected verify-stack code block after numbered step list in docs/scripts.md.");

            return CountNumberedListItems(section.Substring(0, sectionEnd));
        }

        private static int CountNumberedListItems(string text)
        {
            var matches = Regex.Matches(text, @"(?m)^\s*(\d+)\.\s");
            var max = 0;
            foreach (Match match in matches)
            {
                if (int.TryParse(match.Groups[1].Value, out var n) && n > max)
                {
                    max = n;
                }
            }

            return max;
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