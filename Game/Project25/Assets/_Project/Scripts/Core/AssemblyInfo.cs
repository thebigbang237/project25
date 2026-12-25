using System.Runtime.CompilerServices;

// Game.Core: deterministic rules and match state. Plain C# only.
// This assembly must never reference UnityEngine or UnityEditor
// ("No Engine References" is enabled in the asmdef and guarded by a test).
[assembly: InternalsVisibleTo("Game.Core.Tests")]

namespace Game.Core
{
    /// <summary>Stable handle on this assembly for tests and tooling.</summary>
    public static class CoreAssembly
    {
    }
}
