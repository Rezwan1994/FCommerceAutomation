using BizPilotAI.Application;
using BizPilotAI.Domain.Common;
using BizPilotAI.Infrastructure;

namespace BizPilotAI.ArchitectureTests;

public sealed class CleanArchitectureTests
{
    [Fact]
    public void Domain_ShouldNotDependOnApplicationInfrastructureOrApi()
    {
        var domainRefs = typeof(BaseEntity).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        Assert.DoesNotContain("BizPilotAI.Application", domainRefs);
        Assert.DoesNotContain("BizPilotAI.Infrastructure", domainRefs);
        Assert.DoesNotContain("BizPilotAI.Api", domainRefs);
        Assert.DoesNotContain("BizPilotAI.Worker", domainRefs);
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrApi()
    {
        var appRefs = typeof(BizPilotAI.Application.DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        Assert.DoesNotContain("BizPilotAI.Infrastructure", appRefs);
        Assert.DoesNotContain("BizPilotAI.Api", appRefs);
        Assert.DoesNotContain("BizPilotAI.Worker", appRefs);
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOnApiOrWorker()
    {
        var infraRefs = typeof(BizPilotAI.Infrastructure.DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        Assert.DoesNotContain("BizPilotAI.Api", infraRefs);
        Assert.DoesNotContain("BizPilotAI.Worker", infraRefs);
    }
}
