using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace Fallout.Solutions;

/// <summary>
/// Loads MSBuild and the NuGet assemblies it depends on from one .NET SDK directory, separate from the
/// NuGet assemblies that the build project itself uses.
/// </summary>
/// <remarks>
/// The default context can hold only one version of an assembly. The build output contains the
/// <c>NuGet.Frameworks</c> version that Fallout references, and a newer SDK rejects it when it is too old (#731).
/// </remarks>
internal sealed class MSBuildAssemblyLoadContext : AssemblyLoadContext
{
    private const string MSBuildPrefix = "Microsoft.Build";
    private const string NuGetPrefix = "NuGet.";

    private readonly string sdkDirectory;

    /// <summary>
    /// Creates a context that reads assemblies from <paramref name="sdkDirectory"/>, the directory that
    /// contains <c>Microsoft.Build.dll</c>.
    /// </summary>
    public MSBuildAssemblyLoadContext(string sdkDirectory)
        : base("Fallout MSBuild")
    {
        this.sdkDirectory = sdkDirectory;
    }

    /// <summary>
    /// Makes code in the default context use the MSBuild assemblies of this context. NuGet assemblies are not
    /// shared, so the build project keeps its own version.
    /// </summary>
    public void ShareMSBuildWithDefaultContext()
    {
        Default.Resolving += (_, assemblyName) =>
            HasPrefix(assemblyName, MSBuildPrefix) ? LoadFromSdk(assemblyName) : null;
    }

    /// <summary>
    /// Returns <c>null</c> for every assembly that is not part of NuGet, or that the SDK directory doesn't
    /// contain. The runtime then asks the default context.
    /// </summary>
    /// <remarks>
    /// MSBuild assemblies go through the default context on purpose. MSBuild loads its SDK resolvers in contexts
    /// of their own, which get the MSBuild assemblies from the default context. Both must get the same copy, also
    /// when the build output contains one.
    /// </remarks>
    protected override Assembly Load(AssemblyName assemblyName)
    {
        return HasPrefix(assemblyName, NuGetPrefix) ? LoadFromSdk(assemblyName) : null;
    }

    private static bool HasPrefix(AssemblyName assemblyName, string prefix)
    {
        return assemblyName.Name is not null && assemblyName.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    private Assembly LoadFromSdk(AssemblyName assemblyName)
    {
        string path = Path.Combine(sdkDirectory, assemblyName.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
