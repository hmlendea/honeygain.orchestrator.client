using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies members-and-parameters conventions from the rule catalogue:
    /// public fields, write-only properties, explicit caller-information passing,
    /// default-parameter attributes, redundant local shadowing, and ignored
    /// computed results from a closed set of pure string/LINQ APIs.
    /// </summary>
    [TestFixture]
    public sealed class MembersConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoPublicMutableFieldIsDeclared()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<FieldDeclarationSyntax>()
                    .Where(field => !IsConstant(field) && !IsReadOnly(field))
                    .Where(field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword)))
                    .SelectMany(field => field.Declaration.Variables.Select(variable => variable.Identifier.ValueText))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: public fields must be const or readonly; expose properties instead.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoPublicStaticMutableFieldIsDeclared()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<FieldDeclarationSyntax>()
                    .Where(field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword)))
                    .Where(field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)))
                    .Where(field => !field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ReadOnlyKeyword)))
                    .Where(field => !IsConstant(field))
                    .SelectMany(field => field.Declaration.Variables.Select(variable => variable.Identifier.ValueText))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: non-constant public static fields must be readonly or encapsulated.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoWriteOnlyPropertyIsDeclared()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<PropertyDeclarationSyntax>()
                    .Where(property => property.AccessorList is not null &&
                        property.AccessorList.Accessors.All(accessor => accessor.IsKind(SyntaxKind.SetAccessorDeclaration) || accessor.IsKind(SyntaxKind.InitAccessorDeclaration)))
                    .Select(property => property.Identifier.ValueText)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: write-only properties are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoAccessorIgnoresItsValue()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<AccessorDeclarationSyntax>()
                    .Where(accessor => accessor.IsKind(SyntaxKind.SetAccessorDeclaration) || accessor.IsKind(SyntaxKind.InitAccessorDeclaration) || accessor.IsKind(SyntaxKind.AddAccessorDeclaration) || accessor.IsKind(SyntaxKind.RemoveAccessorDeclaration))
                    .Where(accessor => accessor.Body is not null && !accessor.DescendantNodes().OfType<IdentifierNameSyntax>()
                        .Any(identifier => identifier.Identifier.ValueText.Equals("value", StringComparison.Ordinal)))
                    .Select(accessor => accessor.Keyword.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: set/init/add/remove accessors must use value.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenCallerInformationIsNotPassedExplicitly()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] callerAttributes = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ParameterSyntax>()
                    .Where(parameter => parameter.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("Caller", StringComparison.Ordinal)))
                    .Select(parameter => parameter.Identifier.ValueText)
                    .ToArray();

                Assert.That(callerAttributes, Is.Empty, $"{source}: [Caller*] parameters must not be passed explicitly; without declared parameters there is nothing to pass.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenCallerInformationParametersAreLast()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ParameterListSyntax>()
                    .Where(list => list.Parameters.Count > 0)
                    .Where(list => list.Parameters.Take(list.Parameters.Count - 1)
                        .Any(parameter => parameter.AttributeLists.SelectMany(attrList => attrList.Attributes)
                            .Any(attribute => attribute.Name.ToString().Contains("Caller", StringComparison.Ordinal))))
                    .Select(list => list.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: caller-information parameters must be last.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenOptionalAttributesAreWellFormed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ParameterSyntax>()
                    .Where(parameter => parameter.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("DefaultParameterValue", StringComparison.Ordinal)))
                    .Where(parameter => !parameter.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("Optional", StringComparison.Ordinal)))
                    .Select(parameter => parameter.Identifier.ValueText)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: [DefaultParameterValue] must be combined with [Optional].");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoLocalShadowsAContainingMember()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (TypeDeclarationSyntax type in Parse(source).GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    string[] memberNames = type.Members
                        .OfType<PropertyDeclarationSyntax>()
                        .Select(property => property.Identifier.ValueText)
                        .ToArray();

                    string[] locals = type.DescendantNodes()
                        .OfType<VariableDeclaratorSyntax>()
                        .Select(variable => variable.Identifier.ValueText)
                        .Where(name => memberNames.Contains(name, StringComparer.Ordinal))
                        .ToArray();

                    Assert.That(locals, Is.Empty, $"{source}: locals in '{type.Identifier.ValueText}' must not shadow members.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoComputedResultIsIgnored()
        {
            string[] pureMembers = ["Trim", "ToUpper", "ToLower", "Replace", "Substring", "ToString", "Concat"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                InvocationExpressionSyntax[] ignored = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ExpressionStatementSyntax>()
                    .Select(statement => statement.Expression)
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        pureMembers.Contains(access.Name.Identifier.ValueText, StringComparer.Ordinal))
                    .ToArray();

                Assert.That(
                    ignored.Select(invocation => invocation.Expression.ToString()),
                    Is.Empty,
                    $"{source}: the result of a pure string operation must be used.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoArrayIsCreatedExplicitlyForParams()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.ArgumentList.Arguments.Any(argument => argument.Expression is ArrayCreationExpressionSyntax))
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: pass elements directly to params instead of creating an array.");
            }
        }

        private static bool IsConstant(FieldDeclarationSyntax field)
            => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword));

        private static bool IsReadOnly(FieldDeclarationSyntax field)
            => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ReadOnlyKeyword));

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
