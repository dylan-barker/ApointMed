using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace AppointMed.Tests.Architecture;

public class FeatureIsolationTests
{
    private const string FeaturesNamespace = "AppointMed.Api.Features";
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    [Fact]
    public void Features_DoNotDependOnOtherFeatures()
    {
        var featureNames = ApiAssembly.GetTypes()
            .Where(type => type.Namespace is not null &&
                           type.Namespace.StartsWith($"{FeaturesNamespace}.", StringComparison.Ordinal))
            .Select(type => type.Namespace!.Split('.')[3])
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(featureNames);

        foreach (var feature in featureNames)
        {
            var otherFeatures = featureNames
                .Where(name => !string.Equals(name, feature, StringComparison.Ordinal))
                .Select(name => $"{FeaturesNamespace}.{name}")
                .ToArray();

            if (otherFeatures.Length == 0)
            {
                continue;
            }

            var result = Types.InAssembly(ApiAssembly)
                .That()
                .ResideInNamespace($"{FeaturesNamespace}.{feature}")
                .ShouldNot()
                .HaveDependencyOnAny(otherFeatures)
                .GetResult();

            Assert.True(
                result.IsSuccessful,
                $"Feature '{feature}' depends on another feature: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }
    }

    [Fact]
    public void Common_DoesNotDependOnFeatures()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("AppointMed.Api.Common")
            .ShouldNot()
            .HaveDependencyOnAny(FeaturesNamespace, "AppointMed.Api.Infrastructure")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Common depends on Features or Infrastructure: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
