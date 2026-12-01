namespace ArchitectureTests;

public sealed class DependencyTests
{
    [Fact]
    public void Domain_has_no_project_dependencies()
    {
        var references = typeof(Domain.Entities.BaseEntity).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.DoesNotContain("Application", references);
        Assert.DoesNotContain("Infrastructure", references);
        Assert.DoesNotContain("Api", references);
    }

    [Fact]
    public void Application_does_not_reference_infrastructure_or_api()
    {
        var references = typeof(Application.DependencyInjection).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.DoesNotContain("Infrastructure", references);
        Assert.DoesNotContain("Api", references);
    }
}
