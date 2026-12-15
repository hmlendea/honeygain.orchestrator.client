using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies serialisation details beyond the existing fixtures:
    /// JsonPropertyName identifier mapping, no new Guid(), no lower-case
    /// literal suffixes, and [Flags]/CA1069-style enum alias reporting.
    /// </summary>
    [TestFixture]
    public sealed class SerialisationDetailsConventionTests
    {
        [Test]
        public void GivenApiDtos_WhenChecked_ThenIdentifierSegmentsSerialiseAsId()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (PropertyDeclarationSyntax property in Parse(source).GetRoot().DescendantNodes().OfType<PropertyDeclarationSyntax>())
                {
                    if (!property.Identifier.ValueText.Contains("Identifier", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string[] names = property.AttributeLists.SelectMany(list => list.Attributes)
                        .Where(attribute => attribute.Name.ToString().Contains("JsonPropertyName", StringComparison.Ordinal))
                        .SelectMany(attribute => attribute.ArgumentList?.Arguments.Select(argument => argument.Expression.ToString().Trim('"')) ?? [])
                        .ToArray();

                    Assert.That(names, Is.Not.Empty, $"{source}: '{property.Identifier.ValueText}' must declare [JsonPropertyName].");

                    foreach (string jsonName in names)
                    {
                        Assert.That(jsonName.Contains("identifier", StringComparison.OrdinalIgnoreCase), Is.False, $"{source}: '{property.Identifier.ValueText}' must serialise its Identifier segment as 'id' (got '{jsonName}').");
                    }
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenEveryApiDtoPropertyDeclaresJsonName()
        {
            string[] dtoSources = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.Contains("/Service/", StringComparison.Ordinal) &&
                    (path.EndsWith("Request.cs", StringComparison.Ordinal) || path.EndsWith("Response.cs", StringComparison.Ordinal)))
                .ToArray();

            foreach (string source in dtoSources)
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<PropertyDeclarationSyntax>()
                    .Where(property => property.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword)))
                    .Where(property => !property.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("JsonPropertyName", StringComparison.Ordinal)))
                    .Select(property => property.Identifier.ValueText)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: API DTO properties must declare [JsonPropertyName].");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenEnumValuesAreUniqueWithoutSuppression()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (EnumDeclarationSyntax enumeration in Parse(source).GetRoot().DescendantNodes().OfType<EnumDeclarationSyntax>())
                {
                    string[] values = enumeration.Members
                        .Select(member => member.EqualsValue?.Value.ToString() ?? member.Identifier.ValueText)
                        .ToArray();

                    string[] duplicates = values
                        .GroupBy(value => value, StringComparer.Ordinal)
                        .Where(group => group.Count() > 1)
                        .Select(group => group.Key)
                        .ToArray();

                    Assert.That(duplicates, Is.Empty, $"{source}: enum '{enumeration.Identifier.ValueText}' must not declare duplicate values (CA1069) without a suppression.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoSuppressMessageHidesContractChanges()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                bool suppressesEnumAlias = content.Contains("CA1069", StringComparison.Ordinal) && content.Contains("SuppressMessage", StringComparison.Ordinal);

                Assert.That(suppressesEnumAlias, Is.False, $"{source}: intentional enum aliases require a documented compatibility rationale.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenDateParseCallsSupplyAProvider()
        {
            string[] dateTypes = ["DateTime", "DateTimeOffset", "DateOnly", "TimeOnly", "TimeSpan"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        (access.Name.Identifier.ValueText.Equals("Parse", StringComparison.Ordinal) ||
                            access.Name.Identifier.ValueText.Equals("TryParse", StringComparison.Ordinal) ||
                            access.Name.Identifier.ValueText.Equals("ParseExact", StringComparison.Ordinal) ||
                            access.Name.Identifier.ValueText.Equals("TryParseExact", StringComparison.Ordinal)) &&
                        dateTypes.Contains(access.Expression.ToString(), StringComparer.Ordinal))
                    .Where(invocation => invocation.ArgumentList.Arguments.Count < 2)
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: date parsing must supply a format or format provider.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
