using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies mechanically decidable control-flow conventions from the C#
    /// coding instructions and the control-structures rule catalogue.
    /// </summary>
    [TestFixture]
    public sealed class ControlStructuresConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoGotoIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                Assert.That(
                    Parse(source).GetRoot().DescendantNodes().OfType<GotoStatementSyntax>(),
                    Is.Empty,
                    $"{source}: goto is forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoSelfAssignmentIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] assignments = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<AssignmentExpressionSyntax>()
                    .Where(assignment => assignment.Left is IdentifierNameSyntax leftId &&
                        assignment.Right is IdentifierNameSyntax rightId &&
                        string.Equals(leftId.Identifier.ValueText, rightId.Identifier.ValueText, StringComparison.Ordinal))
                    .Select(assignment => assignment.ToString())
                    .ToArray();

                Assert.That(assignments, Is.Empty, $"{source}: self-assignments are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoIdenticalBinaryOperandsAreUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BinaryExpressionSyntax>()
                    .Where(IsSameOperand)
                    .Select(expression => expression.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: identical binary operands are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoNegatedEqualityComparisonIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<PrefixUnaryExpressionSyntax>()
                    .Where(unary => unary.IsKind(SyntaxKind.LogicalNotExpression))
                    .Where(unary => unary.Operand is BinaryExpressionSyntax binary &&
                        (binary.IsKind(SyntaxKind.EqualsExpression) || binary.IsKind(SyntaxKind.NotEqualsExpression)))
                    .Select(unary => unary.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: negated equality comparisons must use the opposite operator.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoConstantCollectionCountComparisonIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Name.Identifier.ValueText == "Count")
                    .Where(invocation => invocation.ArgumentList.Arguments.Count == 0)
                    .SelectMany(GetComparisonsAgainstZero)
                    .Select(expression => expression.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use Any() or the Count/Length property instead of comparing Count() with zero.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoWhereAnyRedundancyIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Name.Identifier.ValueText == "Any" &&
                        access.Expression is InvocationExpressionSyntax where &&
                        where.Expression is MemberAccessExpressionSyntax whereAccess &&
                        whereAccess.Name.Identifier.ValueText == "Where")
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use Any(predicate) instead of Where(predicate).Any().");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoEmptyControlFlowBlockIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BlockSyntax>()
                    .Where(block => block.Parent is IfStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax or TryStatementSyntax or CatchClauseSyntax or SwitchStatementSyntax or UsingStatementSyntax or LockStatementSyntax)
                    .Where(block => block.Statements.Count == 0)
                    .Select(block => block.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: empty control-flow blocks require a statement or an explanatory comment.");
            }
        }

        private static bool IsSameOperand(BinaryExpressionSyntax expression)
        {
            if (expression.Left is IdentifierNameSyntax leftId &&
                expression.Right is IdentifierNameSyntax rightId &&
                string.Equals(leftId.Identifier.ValueText, rightId.Identifier.ValueText, StringComparison.Ordinal))
            {
                return true;
            }

            if (expression.Left is LiteralExpressionSyntax leftLit &&
                expression.Right is LiteralExpressionSyntax rightLit &&
                leftLit.IsKind(rightLit.Kind()) &&
                leftLit.Token.ValueText.Equals(rightLit.Token.ValueText, StringComparison.Ordinal))
            {
                return true;
            }

            return false;
        }

        private static InvocationExpressionSyntax[] GetComparisonsAgainstZero(InvocationExpressionSyntax invocation)
        {
            SyntaxNode? current = invocation.Parent;
            while (current is not null && !(current is BinaryExpressionSyntax || current is ExpressionStatementSyntax))
            {
                current = current.Parent;
            }

            if (current is not BinaryExpressionSyntax binary)
            {
                return [];
            }

            bool comparesAgainstZero = binary.Left is LiteralExpressionSyntax left && IsZeroLiteral(left) ||
                binary.Right is LiteralExpressionSyntax right && IsZeroLiteral(right);

            bool isComparison = binary.IsKind(SyntaxKind.EqualsExpression) ||
                binary.IsKind(SyntaxKind.NotEqualsExpression) ||
                binary.IsKind(SyntaxKind.LessThanExpression) ||
                binary.IsKind(SyntaxKind.LessThanOrEqualExpression) ||
                binary.IsKind(SyntaxKind.GreaterThanExpression) ||
                binary.IsKind(SyntaxKind.GreaterThanOrEqualExpression);

            return comparesAgainstZero && isComparison ? [invocation] : [];
        }

        private static bool IsZeroLiteral(LiteralExpressionSyntax literal)
            => literal.IsKind(SyntaxKind.NumericLiteralExpression) &&
                literal.Token.ValueText.Equals("0", StringComparison.Ordinal);

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
