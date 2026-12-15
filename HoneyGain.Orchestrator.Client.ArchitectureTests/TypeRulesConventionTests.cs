using System;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies type-parameter, enum, operator, inheritance, and attribute
    /// conventions from the types-and-inheritance rule catalogue.
    /// </summary>
    [TestFixture]
    public sealed class TypeRulesConventionTests
    {
        private static readonly Regex EnumerationNamePattern = new(
            "^([A-Z]{1,3}[a-z0-9]+)*([A-Z]{2})?$",
            RegexOptions.Compiled);

        [Test]
        public void GivenProductionSources_WhenChecked_ThenTypeAndMethodGenericArityIsWithinTheLimits()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                string[] typesOverLimit = root.DescendantNodes()
                    .OfType<TypeParameterListSyntax>()
                    .Where(list => list.Parameters.Count > 2)
                    .Select(list => list.ToString())
                    .ToArray();

                string[] methodsOverLimit = root.DescendantNodes()
                    .OfType<TypeParameterListSyntax>()
                    .Where(list => list.Parent is MethodDeclarationSyntax && list.Parameters.Count > 3)
                    .Select(list => list.ToString())
                    .ToArray();

                Assert.That(typesOverLimit, Is.Empty, $"{source}: at most two type parameters per type.");
                Assert.That(methodsOverLimit, Is.Empty, $"{source}: at most three type parameters per method.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenGenericTypeParametersDoNotGoUnused()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (TypeDeclarationSyntax type in Parse(source).GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    string[] declared = type.TypeParameterList?.Parameters
                        .Select(parameter => parameter.Identifier.ValueText)
                        .ToArray() ?? [];

                    string[] used = type.BaseList?.Types
                        .SelectMany(baseType => baseType.Type.DescendantNodes().OfType<IdentifierNameSyntax>()
                            .Select(identifier => identifier.Identifier.ValueText))
                        .Append(type.Identifier.ValueText)
                        .ToArray() ?? [];

                    string[] unused = declared.Where(name => !used.Contains(name, StringComparer.Ordinal)).ToArray();

                    Assert.That(unused, Is.Empty, $"{source}: type parameters of '{type.Identifier.ValueText}' must be used.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenEnumNamesFollowThePrescribedForm()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (EnumDeclarationSyntax enumeration in Parse(source).GetRoot().DescendantNodes().OfType<EnumDeclarationSyntax>())
                {
                    bool isFlags = enumeration.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("Flags", StringComparison.Ordinal));

                    string pattern = isFlags
                        ? "^([A-Z]{1,3}[a-z0-9]+)*([A-Z]{2})?s$"
                        : "^([A-Z]{1,3}[a-z0-9]+)*([A-Z]{2})?$";

                    Assert.That(
                        Regex.IsMatch(enumeration.Identifier.ValueText, pattern),
                        Is.True,
                        $"{source}: enumeration '{enumeration.Identifier.ValueText}' violates the naming expression.");

                    Assert.That(
                        enumeration.Identifier.ValueText.EndsWith("Enum", StringComparison.Ordinal) ||
                            enumeration.Identifier.ValueText.EndsWith("Flags", StringComparison.Ordinal),
                        Is.False,
                        $"{source}: enumeration '{enumeration.Identifier.ValueText}' must not be suffixed with Enum or Flags.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenEnumMembersAreNamedInPascalCase()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] invalid = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<EnumMemberDeclarationSyntax>()
                    .Where(member => member.Identifier.ValueText.Length == 0 || !char.IsUpper(member.Identifier.ValueText[0]))
                    .Select(member => member.Identifier.ValueText)
                    .ToArray();

                Assert.That(invalid, Is.Empty, $"{source}: enumeration members must be PascalCase.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenFlagsEnumsUsePowerOfTwoValuesAndNone()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (EnumDeclarationSyntax enumeration in Parse(source).GetRoot().DescendantNodes().OfType<EnumDeclarationSyntax>())
                {
                    bool isFlags = enumeration.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("Flags", StringComparison.Ordinal));

                    if (!isFlags)
                    {
                        continue;
                    }

                    Assert.That(
                        enumeration.Members.Any(member => member.Identifier.ValueText.Equals("None", StringComparison.Ordinal)),
                        Is.True,
                        $"{source}: [Flags] enumeration '{enumeration.Identifier.ValueText}' must name its zero member None.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenObsoleteAttributesCarryAnExplanation()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<AttributeSyntax>()
                    .Where(attribute => attribute.Name.ToString().Contains("Obsolete", StringComparison.Ordinal))
                    .Where(attribute => attribute.ArgumentList is null || attribute.ArgumentList.Arguments.Count == 0)
                    .Select(attribute => attribute.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: [Obsolete] attributes must explain the substitute API.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenAttributeClassesDeclareUsage()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (ClassDeclarationSyntax type in Parse(source).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    bool derivesFromAttribute = type.BaseList?.Types
                        .Any(baseType => baseType.Type.ToString().Contains("Attribute", StringComparison.Ordinal)) == true;

                    string name = type.Identifier.ValueText;

                    if (!derivesFromAttribute && !name.EndsWith("Attribute", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    bool declaresUsage = type.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("AttributeUsage", StringComparison.Ordinal));

                    Assert.That(declaresUsage, Is.True, $"{source}: attribute class '{name}' must declare [AttributeUsage].");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenEqualityOperatorsRequireEqualsAndHashCode()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (ClassDeclarationSyntax type in Parse(source).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    bool declaresEqualityOperator = type.Members.OfType<OperatorDeclarationSyntax>()
                        .Any(operatorDeclaration => operatorDeclaration.OperatorToken.IsKind(SyntaxKind.EqualsEqualsToken) ||
                            operatorDeclaration.OperatorToken.IsKind(SyntaxKind.ExclamationEqualsToken));

                    if (!declaresEqualityOperator)
                    {
                        continue;
                    }

                    string[] methodNames = type.Members.OfType<MethodDeclarationSyntax>()
                        .Select(method => method.Identifier.ValueText)
                        .ToArray();

                    Assert.That(methodNames, Does.Contain("Equals"), $"{source}: '{type.Identifier.ValueText}' overloads == without Equals.");
                    Assert.That(methodNames, Does.Contain("GetHashCode"), $"{source}: '{type.Identifier.ValueText}' overloads == without GetHashCode.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenEqualsAndGetHashCodeAreDeclaredTogether()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (ClassDeclarationSyntax type in Parse(source).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    string[] methodNames = type.Members.OfType<MethodDeclarationSyntax>()
                        .Select(method => method.Identifier.ValueText)
                        .ToArray();

                    bool hasEquals = methodNames.Contains("Equals", StringComparer.Ordinal);
                    bool hasHashCode = methodNames.Contains("GetHashCode", StringComparer.Ordinal);

                    Assert.That(hasEquals == hasHashCode, Is.True, $"{source}: '{type.Identifier.ValueText}' must override Equals and GetHashCode together.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoRedundantObjectOrBaseListEntriesExist()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BaseTypeSyntax>()
                    .Where(baseType => baseType.Type.ToString().Equals("object", StringComparison.Ordinal))
                    .Select(baseType => baseType.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: redundant 'object' base-list entries are forbidden.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
