using Fallout.Common;
using Fallout.Common.Tools.GitVersion;

namespace Fallout.Components;

public interface IHasGitVersion : IFalloutBuild
{
    [GitVersion(NoFetch = true)]
    [Required]
    GitVersion Versioning => TryGetValue(() => Versioning);
}
