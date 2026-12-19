using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace UserManagementAPI.Tests
{
    /// <summary>
    /// Guards alignment between Makefile targets and the README Makefile shortcuts table.
    /// </summary>
    public class MakefileSyncTests
    {
        [Fact]
        public void Readme_MakefileShortcutsTable_IncludesEveryDocumentedTarget()
        {
            var repoRoot = FindRepositoryRoot();
            var makefilePath = Path.Combine(repoRoot, "Makefile");
            var readmePath = Path.Combine(repoRoot, "README.md");
            Assert.True(File.Exists(makefilePath), $"Expected {makefilePath} to exist.");
            Assert.True(File.Exists(readmePath), $"Expected {readmePath} to exist.");

            var targets = ReadMakefileTargetsWithHelp(File.ReadAllText(makefilePath));
            var readme = File.ReadAllText(readmePath);

            Assert.NotEmpty(targets);
            foreach (var target in targets)
            {
                Assert.Contains($"| `make {target}` |", readme);
            }
        }

        [Fact]
        public void Glossary_MentionsMakefileSyncGuard()
        {
            var repoRoot = FindRepositoryRoot();
            var glossaryPath = Path.Combine(repoRoot, "docs", "glossary.md");
            Assert.True(File.Exists(glossaryPath), $"Expected {glossaryPath} to exist.");

            var content = File.ReadAllText(glossaryPath);
            Assert.Contains("MakefileSyncTests", content);
            Assert.Contains("README.md", content);
        }

        private static IReadOnlyList<string> ReadMakefileTargetsWithHelp(string makefileContent)
        {
            var matches = Regex.Matches(makefileContent, @"(?m)^([a-zA-Z0-9_-]+):.*##");
            return matches
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .Distinct()
                .OrderBy(t => t, StringComparer.Ordinal)
                .ToList();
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