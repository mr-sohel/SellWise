using SellWise.Application.Common.Models;
using SellWise.Domain.Entities;
using SellWise.Infrastructure.Persistence;
using SellWise.Web.Controllers;

namespace SellWise.Tests.Architecture;

/// <summary>
/// Enforces the Clean Architecture dependency rule: Domain knows nothing, Application knows
/// only Domain, Infrastructure knows Application + Domain, and Web composes everything.
/// </summary>
public class ArchitectureTests
{
    private static string[] ReferencesOf(Type type) =>
        type.Assembly.GetReferencedAssemblies()
            .Select(assembly => assembly.Name ?? string.Empty)
            .ToArray();

    [Fact]
    public void Domain_DoesNotReferenceOuterLayersOrFrameworkInfrastructure()
    {
        var references = ReferencesOf(typeof(Product));

        Assert.DoesNotContain("SellWise.Application", references);
        Assert.DoesNotContain("SellWise.Infrastructure", references);
        Assert.DoesNotContain("SellWise.Web", references);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", references);
        Assert.DoesNotContain("Microsoft.AspNetCore.Identity", references);
        Assert.DoesNotContain("Cortex.Mediator", references);
        Assert.DoesNotContain("FluentValidation", references);
    }

    [Fact]
    public void Application_DoesNotReferenceInfrastructureOrWeb()
    {
        var references = ReferencesOf(typeof(Result));

        Assert.DoesNotContain("SellWise.Infrastructure", references);
        Assert.DoesNotContain("SellWise.Web", references);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", references);
        Assert.DoesNotContain("Microsoft.AspNetCore.Identity", references);
        Assert.DoesNotContain("Microsoft.Data.SqlClient", references);
        Assert.DoesNotContain("QuestPDF", references);
    }

    [Fact]
    public void Infrastructure_ReferencesApplicationButNotWeb()
    {
        var references = ReferencesOf(typeof(AppDbContext));

        Assert.Contains("SellWise.Application", references);
        Assert.Contains("SellWise.Domain", references);
        Assert.DoesNotContain("SellWise.Web", references);
    }

    [Fact]
    public void Web_ReferencesApplicationAndInfrastructure()
    {
        var references = ReferencesOf(typeof(BaseController));

        Assert.Contains("SellWise.Application", references);
        Assert.Contains("SellWise.Infrastructure", references);
    }
}
