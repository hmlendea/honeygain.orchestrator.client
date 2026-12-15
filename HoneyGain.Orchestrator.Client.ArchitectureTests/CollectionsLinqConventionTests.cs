using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies collection and LINQ directives from the
    /// collections-and-LINQ catalogue that the existing fixtures do not
    /// already cover.
    /// </summary>
    [TestFixture]
    public sealed class CollectionsLinqConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoCollectionPropertyReturnsACopy()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<PropertyDeclarationSyntax>()
                    .Where(property => property.ExpressionBody is not null &&
                        property.ExpressionBody.Expression.DescendantNodes().OfType<InvocationExpressionSyntax>()
                            .Any(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                                access.Name.Identifier.ValueText is "ToList" or "ToArray"))
                    .Select(property => property.Identifier.ValueText)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: collection properties must not return a copy via ToList()/ToArray().");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoChainedOrderByIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Name.Identifier.ValueText.Equals("OrderBy", StringComparison.Ordinal) &&
                        access.Expression is InvocationExpressionSyntax inner &&
                        inner.Expression is MemberAccessExpressionSyntax innerAccess &&
                        innerAccess.Name.Identifier.ValueText.Equals("OrderBy", StringComparison.Ordinal))
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use OrderBy(...).ThenBy(...) instead of chaining OrderBy.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoCollectionCountIsComparedForEmptiness()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BinaryExpressionSyntax>()
                    .Where(expression => expression.IsKind(SyntaxKind.EqualsExpression) || expression.IsKind(SyntaxKind.NotEqualsExpression) ||
                        expression.IsKind(SyntaxKind.GreaterThanExpression) || expression.IsKind(SyntaxKind.GreaterThanOrEqualExpression) ||
                        expression.IsKind(SyntaxKind.LessThanExpression) || expression.IsKind(SyntaxKind.LessThanOrEqualExpression))
                    .Where(expression => IsCountComparedToZero(expression))
                    .Select(expression => expression.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use Any() to test for elements; never compare Count with zero.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoCollectionIsPassedToItsOwnMethod()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Expression is IdentifierNameSyntax receiver &&
                        invocation.ArgumentList.Arguments.Any(argument => argument.Expression is IdentifierNameSyntax argId &&
                            argId.Identifier.ValueText.Equals(receiver.Identifier.ValueText, StringComparison.Ordinal)))
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: never pass a collection to its own methods (for example list.AddRange(list)).");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenContainsIsUsedInsteadOfAnyEquality()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Name.Identifier.ValueText.Equals("Any", StringComparison.Ordinal) &&
                        invocation.ArgumentList.Arguments.Count == 1 &&
                        invocation.ArgumentList.Arguments[0].Expression is SimpleLambdaExpressionSyntax lambda &&
                        lambda.Body is BinaryExpressionSyntax binary &&
                        (binary.IsKind(SyntaxKind.EqualsExpression) || binary.IsKind(SyntaxKind.NotEqualsExpression)))
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use Contains(value) instead of Any(x => x == value).");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoNonPublicCollectionMethodReturnsAnInterfaceItConstructs()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => !method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword) || modifier.IsKind(SyntaxKind.ProtectedKeyword)))
                    .Where(method => method.ReturnType.ToString().Contains("IEnumerable", StringComparison.Ordinal))
                    .Where(method => method.Body is not null &&
                        method.DescendantNodes().OfType<ReturnStatementSyntax>()
                            .Any(statement => statement.Expression is CollectionExpressionSyntax or ObjectCreationExpressionSyntax))
                    .Select(method => method.Identifier.ValueText)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: non-public helpers must declare the concrete type they construct (CA1859).");
            }
        }

        private static bool IsCountComparedToZero(BinaryExpressionSyntax expression)
        {
            bool leftIsCount = IsCountOrLength(expression.Left);
            bool rightIsCount = IsCountOrLength(expression.Right);
            bool leftIsZero = IsZeroLiteral(expression.Left);
            bool rightIsZero = IsZeroLiteral(expression.Right);

            return (leftIsCount && rightIsZero) || (rightIsCount && leftIsZero);
        }

        private static bool IsCountOrLength(ExpressionSyntax expression)
        {
            if (expression is MemberAccessExpressionSyntax access)
            {
                return access.Name.Identifier.ValueText is "Count" or "Length";
            }

            if (expression is InvocationExpressionSyntax invocation &&
                invocation.Expression is MemberAccessExpressionSyntax invocationAccess)
            {
                return invocationAccess.Name.Identifier.ValueText.Equals("Count", StringComparison.Ordinal);
            }

            return false;
        }

        private static bool IsZeroLiteral(ExpressionSyntax expression)
            => expression is LiteralExpressionSyntax literal &&
                literal.IsKind(SyntaxKind.NumericLiteralExpression) &&
                literal.Token.ValueText.Equals("0", StringComparison.Ordinal);

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
