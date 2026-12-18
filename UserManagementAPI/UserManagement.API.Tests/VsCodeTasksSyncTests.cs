using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace UserManagementAPI.Tests
{
    /// <summary>
    /// Guards alignment between VS Code task labels and docs/vscode-setup.md.
    /// </summary>
    public class VsCodeTasksSyncTests
    {
        [Fact]
        public void VsCodeSetup_TaskTable_IncludesEveryTasksJsonLabel()
        {
            var repoRoot = FindRepositoryRoot();
            var tasksPath = Path.Combine(repoRoot, ".vscode", "tasks.json");
            var setupPath = Path.Combine(repoRoot, "docs", "vscode-setup.md");
            Assert.True(File.Exists(tasksPath), $"Expected {tasksPath} to exist.");
            Assert.True(File.Exists(setupPath), $"Expected {setupPath} to exist.");

            var tasksContent = File.ReadAllText(tasksPath);
            var setupContent = File.ReadAllText(setupPath);
            var labels = ReadTaskLabels(tasksContent);

            Assert.NotEmpty(labels);
            foreach (var label in labels)
            {
                Assert.Contains($"| `{label}` |", setupContent);
            }
        }

        [Fact]
        public void Glossary_MentionsVsCodeTasksSyncGuard()
        {
            var repoRoot = FindRepositoryRoot();
            var glossaryPath = Path.Combine(repoRoot, "docs", "glossary.md");
            Assert.True(File.Exists(glossaryPath), $"Expected {glossaryPath} to exist.");

            var content = File.ReadAllText(glossaryPath);
            Assert.Contains("VsCodeTasksSyncTests", content);
            Assert.Contains("vscode-setup.md", content);
        }

        private static IReadOnlyList<string> ReadTaskLabels(string tasksJsonContent)
        {
            var matches = Regex.Matches(tasksJsonContent, @"""label""\s*:\s*""([^""]+)""");
            return matches
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .Distinct()
                .OrderBy(l => l, StringComparer.Ordinal)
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