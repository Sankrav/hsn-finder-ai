using Xunit;

namespace Sankra.HsnFinder.Api.Tests;

public class ProjectScaffoldTests
{
    [Fact]
    public void CanLoadTestAssembly()
    {
        var assembly = typeof(ProjectScaffoldTests).Assembly;
        Assert.NotNull(assembly);
        Assert.Contains("Sankra.HsnFinder.Api.Tests", assembly.FullName ?? "");
    }
}
