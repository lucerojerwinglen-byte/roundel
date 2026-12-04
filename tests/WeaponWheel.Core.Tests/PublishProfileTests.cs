using System.Xml.Linq;
using Xunit;

namespace WeaponWheel.Core.Tests;

/// <summary>#47: the win-x64 publish profile makes a self-contained Release publish into the repo's publish/ folder.</summary>
public class PublishProfileTests
{
    private const string Pubxml = @"src\WeaponWheel\Properties\PublishProfiles\win-x64.pubxml";

    private static string? Prop(string name) =>
        XDocument.Parse(RepoFiles.Read(Pubxml)).Descendants().FirstOrDefault(e => e.Name.LocalName == name)?.Value.Trim();

    [Fact]
    public void Publish_profile_builds_the_Release_configuration() => Assert.Equal("Release", Prop("Configuration"));

    [Fact]
    public void Publish_profile_targets_the_win_x64_runtime() => Assert.Equal("win-x64", Prop("RuntimeIdentifier"));

    [Fact]
    public void Publish_profile_is_self_contained() => Assert.Equal("true", Prop("SelfContained")?.ToLowerInvariant());

    [Fact]
    public void Publish_profile_does_not_use_single_file_because_WPF_extracts_native_DLLs_to_temp()
    {
        var v = Prop("PublishSingleFile");
        Assert.True(v is null || v.Equals("false", StringComparison.OrdinalIgnoreCase), $"PublishSingleFile was '{v}'");
    }

    [Fact]
    public void Publish_profile_does_not_trim_because_trimming_is_unsupported_for_WPF()
    {
        var v = Prop("PublishTrimmed");
        Assert.True(v is null || v.Equals("false", StringComparison.OrdinalIgnoreCase), $"PublishTrimmed was '{v}'");
    }

    [Fact]
    public void Publish_profile_writes_to_the_repo_root_publish_folder()
    {
        var dir = Prop("PublishDir");
        Assert.False(string.IsNullOrEmpty(dir), "PublishDir missing (or profile not written yet)");
        var pubxmlFolder = Path.GetDirectoryName(RepoFiles.Path_(Pubxml))!;
        var projectFolder = RepoFiles.Path_(@"src\WeaponWheel");
        var resolved = dir!.Replace("$(MSBuildProjectDirectory)", projectFolder)
                           .Replace("$(MSBuildThisFileDirectory)", pubxmlFolder + Path.DirectorySeparatorChar)
                           .Replace('/', Path.DirectorySeparatorChar);
        Assert.DoesNotContain("$(", resolved);
        if (!Path.IsPathRooted(resolved)) resolved = Path.Combine(projectFolder, resolved);
        var full = Path.GetFullPath(resolved).TrimEnd(Path.DirectorySeparatorChar);
        Assert.Equal(RepoFiles.Path_("publish").TrimEnd(Path.DirectorySeparatorChar), full, ignoreCase: true);
    }

    [Fact] // #51: Roundel is English only; dropping the other 13 languages saves about 16 MB
    public void Publish_profile_keeps_only_English_satellite_resources() => Assert.Equal("en", Prop("SatelliteResourceLanguages"));

    [Fact]
    public void App_project_declares_Roundel_version_1_0_0() => Assert.Equal("1.0.0", RepoFiles.CsprojVersion());
}
