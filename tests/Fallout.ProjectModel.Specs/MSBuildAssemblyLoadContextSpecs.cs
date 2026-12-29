using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Fallout.Build.Shared;
using Fallout.Common.IO;
using Fallout.Solutions;
using FluentAssertions;
using Microsoft.Build.Locator;
using Xunit;

namespace Fallout.Common.Specs;

public class MSBuildAssemblyLoadContextSpecs
{
    [Fact]
    public void Project_evaluation_uses_the_NuGet_version_of_the_SDK()
    {
        // Arrange
        var rootDirectory = FalloutPaths.TryGetRootDirectoryFrom(EnvironmentInfo.WorkingDirectory).NotNull();
        var solution = (rootDirectory / "fallout.slnx").ReadSolution();
        var project = solution.Projects.Single(x => x.Name == "Fallout.ProjectModel");

        // Act
        var msbuild = project.GetMSBuildProject().GetType().Assembly;
        var nuget = AssemblyLoadContext.GetLoadContext(msbuild).LoadFromAssemblyName(new AssemblyName("NuGet.Frameworks"));

        // Assert
        Path.GetDirectoryName(nuget.Location).Should().Be(Path.GetDirectoryName(msbuild.Location));
    }

    [Fact]
    public void An_MSBuild_assembly_in_the_build_output_wins_over_the_SDK_copy()
    {
        // Arrange
        var outputAssembly = typeof(MSBuildLocator).Assembly;
        var sdkDirectory = AbsolutePath.Temp("fallout-msbuild-load-context").CreateDirectory();
        File.Copy(outputAssembly.Location, sdkDirectory / Path.GetFileName(outputAssembly.Location));
        var context = new MSBuildAssemblyLoadContext(sdkDirectory);

        // Act
        var assembly = context.LoadFromAssemblyName(outputAssembly.GetName());

        // Assert
        assembly.Should().BeSameAs(outputAssembly);
        sdkDirectory.DeleteDirectory();
    }

    [Fact]
    public void The_build_project_keeps_its_own_NuGet_version()
    {
        // Arrange
        ProjectModelTasks.Initialize();

        // Act
        var nuget = AssemblyLoadContext.Default.LoadFromAssemblyName(new AssemblyName("NuGet.Frameworks"));

        // Assert
        Path.GetDirectoryName(nuget.Location).Should().Be(Path.GetDirectoryName(typeof(ProjectModelTasks).Assembly.Location));
    }
}
