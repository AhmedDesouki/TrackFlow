using FluentAssertions;
using NetArchTest.Rules;

namespace TrackFlow.API.Tests.Architecture;

public sealed class DependencyRuleTests
{
    [Fact]
    public void Domain_MustNotDependOn_OtherTrackFlowAssemblies()
    {
        var result = Types.InAssembly(typeof(TrackFlow.Domain.Abstractions.IClock).Assembly)
            .Should()
            .NotHaveDependencyOnAny(
                "TrackFlow.Application",
                "TrackFlow.Infrastructure",
                "TrackFlow.API")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: $"Domain must not depend on outer layers. Failing types: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Application_MustNotDependOn_InfrastructureOrApi()
    {
        var result = Types.InAssembly(typeof(TrackFlow.Application.Auth.Services.IAuthService).Assembly)
            .Should()
            .NotHaveDependencyOnAny(
                "TrackFlow.Infrastructure",
                "TrackFlow.API")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: $"Application must not depend on Infrastructure or API. Failing types: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Infrastructure_MustNotDependOn_Api()
    {
        var result = Types.InAssembly(typeof(TrackFlow.Infrastructure.Persistence.TrackFlowDbContext).Assembly)
            .Should()
            .NotHaveDependencyOnAny("TrackFlow.API")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: $"Infrastructure must not depend on API. Failing types: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
