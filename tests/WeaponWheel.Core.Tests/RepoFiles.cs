using Xunit;

namespace WeaponWheel.Core.Tests;

/// <summary>Finds the repo root and reads repo files for the "repo file" tests (publish profile, installer, README).</summary>
internal static class RepoFiles
{
    public static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !(Directory.Exists(Path.Combine(dir.FullName, "src")) && Directory.Exists(Path.Combine(dir.FullName, "tests"))))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root not found");
    }

    public static string Path_(string relative) => Path.GetFullPath(Path.Combine(Root(), relative));

    /// <summary>Reads a repo file; fails the test with a clear message if it is not there yet.</summary>
    public static string Read(string relative)
    {
        var path = Path_(relative);
        Assert.True(File.Exists(path), $"{relative} not written yet");
        return File.ReadAllText(path);
    }

    public static string CsprojVersion()
    {
        var doc = System.Xml.Linq.XDocument.Parse(Read(@"src\WeaponWheel\WeaponWheel.csproj"));
        return doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Version")?.Value.Trim() ?? "";
    }
}
