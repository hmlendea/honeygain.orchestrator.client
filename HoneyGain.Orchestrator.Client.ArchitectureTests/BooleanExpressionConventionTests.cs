using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies the boolean-expression limits from the coding instructions:
    /// at most three clauses of one logical operator kind, no mixing of
    /// &amp;&amp; and ||, no negated multi-clause lambdas, and nullable
    /// equality-call guards replacing == on strings.
    /// </summary>
    [TestFixture]
    public sealed class BooleanExpressionConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenBooleanExpressionsRespectClauseLimits()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (BinaryExpressionSyntax expression in Parse(source).GetRoot().DescendantNodes().OfType<BinaryExpressionSyntax>())
                {
                    if (!IsLogicalChain(expression))
                    {
                        continue;
                    }

                    AssertOutcome(source, expression);
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoBooleanExpressionMixesLogicalOperators()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BinaryExpressionSyntax>()
                    .Where(expression => expression.IsKind(SyntaxKind.LogicalAndExpression) || expression.IsKind(SyntaxKind.LogicalOrExpression))
                    .Where(expression => expression.Ancestors().OfType<BinaryExpressionSyntax>()
                        .TakeWhile(ancestor => ancestor.IsKind(SyntaxKind.LogicalAndExpression) || ancestor.IsKind(SyntaxKind.LogicalOrExpression))
                        .Any(ancestor => ancestor.Kind() != expression.Kind()))
                    .Select(expression => expression.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: never mix && and || in one boolean expression, even with parentheses.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoNegatedLambdaContainsANegation()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<PrefixUnaryExpressionSyntax>()
                    .Where(unary => unary.IsKind(SyntaxKind.LogicalNotExpression))
                    .Where(unary => unary.Operand is InvocationExpressionSyntax invocation &&
                        invocation.ArgumentList.Arguments.Any(argument =>
                            argument.Expression is SimpleLambdaExpressionSyntax lambda &&
                            lambda.DescendantNodes().OfType<PrefixUnaryExpressionSyntax>()
                                .Any(inner => inner.IsKind(SyntaxKind.LogicalNotExpression))))
                    .Select(unary => unary.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: prefer All(IsPermitted) over !Any(x => !IsPermitted(x)).");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenStringEqualityUsesStaticEqualsWithComparison()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BinaryExpressionSyntax>()
                    .Where(expression => expression.IsKind(SyntaxKind.EqualsExpression) || expression.IsKind(SyntaxKind.NotEqualsExpression))
                    .Where(expression => expression.Left is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression) &&
                        !literal.Token.ValueText.Equals("null", StringComparison.Ordinal))
                    .Select(expression => expression.ToString())
                    .ToArray();

                string[] instanceEquals = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Name.Identifier.ValueText.Equals("Equals", StringComparison.Ordinal) &&
                        access.Expression is IdentifierNameSyntax identifier &&
                        !identifier.Identifier.ValueText.Equals("string", StringComparison.Ordinal))
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access2 &&
                        access2.Expression.ToString().Contains("string", StringComparison.Ordinal) is false)
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: compare strings with string.Equals(a, b, StringComparison).");
                Assert.That(instanceEquals, Is.Empty, $"{source}: prefer static Equals(a, b) over instance .Equals() where semantics agree.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenRedundantBooleanLiteralsAreAbsent()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BinaryExpressionSyntax>()
                    .Where(expression => expression.Left is LiteralExpressionSyntax left &&
                        (left.IsKind(SyntaxKind.TrueLiteralExpression) || left.IsKind(SyntaxKind.FalseLiteralExpression)))
                    .Where(expression => expression.IsKind(SyntaxKind.LogicalAndExpression) || expression.IsKind(SyntaxKind.LogicalOrExpression) || expression.IsKind(SyntaxKind.EqualsExpression) || expression.IsKind(SyntaxKind.NotEqualsExpression))
                    .Select(expression => expression.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: redundant boolean literals (x == true, x || false) are forbidden.");
            }
        }

        private static void AssertOutcome(string source, BinaryExpressionSyntax expression)
        {
            (int clauses, SyntaxKind kind) = Measure(expression);

            Assert.That(clauses <= 3, Is.True, $"{source}: boolean expression has {clauses} clauses (maximum 3): {expression}");
            Assert.That(kind == SyntaxKind.LogicalAndExpression || kind == SyntaxKind.LogicalOrExpression, Is.True, $"{source}: boolean expression must use one operator kind: {expression}");
        }

        private static (int Clauses, SyntaxKind Kind) Measure(BinaryExpressionSyntax root)
        {
            int clauses = 0;
            SyntaxKind kind = root.Kind();
            MeasureInto(root, kind, ref clauses);
            return (clauses, kind);
        }

        private static void MeasureInto(ExpressionSyntax expression, SyntaxKind kind, ref int clauses)
        {
            if (expression is BinaryExpressionSyntax binary && binary.Kind() == kind)
            {
                MeasureInto(binary.Left, kind, ref clauses);
                MeasureInto(binary.Right, kind, ref clauses);
                return;
            }

            if (expression is ParenthesizedExpressionSyntax parenthesized)
            {
                MeasureInto(parenthesized.Expression, kind, ref clauses);
                return;
            }

            clauses++;
        }

        private static bool IsLogicalChain(BinaryExpressionSyntax expression)
            => expression.Ancestors().OfType<BinaryExpressionSyntax>()
                .Any(ancestor => ancestor.IsKind(SyntaxKind.LogicalAndExpression) || ancestor.IsKind(SyntaxKind.LogicalOrExpression)) is false &&
                (expression.IsKind(SyntaxKind.LogicalAndExpression) || expression.IsKind(SyntaxKind.LogicalOrExpression));

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
