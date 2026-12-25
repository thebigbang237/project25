using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class ArchitectureTests
    {
        [Test]
        public void CoreAssembly_DoesNotReferenceUnity()
        {
            var unityReferences = typeof(CoreAssembly).Assembly
                .GetReferencedAssemblies()
                .Select(a => a.Name)
                .Where(n => n.StartsWith("UnityEngine") || n.StartsWith("UnityEditor"))
                .ToArray();

            Assert.IsEmpty(unityReferences,
                "Game.Core must stay engine-free so the same rules can run on a server.");
        }
    }
}
