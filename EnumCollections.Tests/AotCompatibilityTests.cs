using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace EnumCollections.Tests;

[TestFixture]
public class AotCompatibilityTests
{
    [Test]
    public void Assembly_HasIsTrimmableAndIsAotCompatibleMetadata()
    {
        var metadata = typeof(EnumSet<>).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .ToDictionary(static attr => attr.Key, static attr => attr.Value);

        Assert.That(metadata, Does.ContainKey("IsTrimmable"));
        Assert.That(metadata["IsTrimmable"], Is.EqualTo("True"));

#if NET10_0_OR_GREATER
        // The .NET SDK emits the IsAotCompatible assembly metadata attribute starting with net10.0.
        Assert.That(metadata, Does.ContainKey("IsAotCompatible"));
        Assert.That(metadata["IsAotCompatible"], Is.EqualTo("True"));
#endif
    }
}
