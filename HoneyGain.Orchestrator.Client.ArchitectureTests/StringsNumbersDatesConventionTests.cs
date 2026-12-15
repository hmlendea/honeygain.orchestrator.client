using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies strings, numbers, dates, repeated-literal extraction, and
    /// char-overload conventions from the strings-numbers-dates catalogue
    /// and the coding instructions.
    /// </summary>
    [TestFixture]
    public sealed class StringsNumbersDatesConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenLowercaseLiteralSuffixesAreNotUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<LiteralExpressionSyntax>()
                    .Select(literal => literal.Token.ValueText)
                    .Where(text => EndsWithLowercaseSuffix(text))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: numeric literal suffixes must be uppercase.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoFloatEqualityComparisonIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BinaryExpressionSyntax>()
                    .Where(expression => expression.IsKind(SyntaxKind.EqualsExpression) || expression.IsKind(SyntaxKind.NotEqualsExpression))
                    .Where(expression => IsFloatingLiteral(expression.Left) || IsFloatingLiteral(expression.Right))
                    .Select(expression => expression.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: floating-point values must not be compared with == or !=.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoNaNEqualityComparisonIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(content.Contains("double.NaN", StringComparison.Ordinal) && content.Contains("==", StringComparison.Ordinal),
                    Is.False,
                    $"{source}: compare NaN with double.IsNaN, never equality.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenEmptyGuidIsNotConstructedViaNew()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => creation.Type.ToString().Equals("Guid", StringComparison.Ordinal))
                    .Select(creation => creation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use Guid.NewGuid() or Guid.Empty.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoDateTimeNowOrParseWithoutProviderExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                string[] forbidden = ["DateTime.Now", "DateTime.Parse(", "DateTimeOffset.Parse(", "DateTime.Today"];

                Assert.That(
                    forbidden.Where(content.Contains).ToArray(),
                    Is.Empty,
                    $"{source}: parse dates with a format provider and measure elapsed time with Stopwatch.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoSubstringBeforeIndexOfIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Expression is InvocationExpressionSyntax inner &&
                        inner.Expression is MemberAccessExpressionSyntax innerAccess &&
                        innerAccess.Name.Identifier.ValueText.Equals("Substring", StringComparison.Ordinal) &&
                        (access.Name.Identifier.ValueText.Equals("IndexOf", StringComparison.Ordinal) || access.Name.Identifier.ValueText.Equals("LastIndexOf", StringComparison.Ordinal)))
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use the start-index IndexOf overloads instead of Substring first.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenRepeatedLiteralsAreExtractedToConstants()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                HashSet<string> constantValues = root.DescendantNodes()
                    .OfType<FieldDeclarationSyntax>()
                    .Where(field => IsConstant(field))
                    .SelectMany(field => field.Declaration.Variables)
                    .Select(variable => variable.Initializer?.Value)
                    .OfType<LiteralExpressionSyntax>()
                    .Where(literal => literal.IsKind(SyntaxKind.StringLiteralExpression))
                    .Select(literal => literal.Token.ValueText)
                    .ToHashSet(StringComparer.Ordinal);

                string[] repeated = root.DescendantNodes()
                    .OfType<LiteralExpressionSyntax>()
                    .Where(literal => literal.IsKind(SyntaxKind.StringLiteralExpression))
                    .Where(literal => literal.Token.ValueText.Length >= 5)
                    .Where(literal => literal.Parent is not AttributeArgumentSyntax)
                    .Where(literal => constantValues.Contains(literal.Token.ValueText) is false)
                    .Select(literal => literal.Token.ValueText)
                    .GroupBy(value => value, StringComparer.Ordinal)
                    .Where(group => group.Count() >= 3)
                    .Select(group => group.Key)
                    .ToArray();

                Assert.That(repeated, Is.Empty, $"{source}: repeated string literals (5+ characters, 3+ times) must be extracted into named constants.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenSingleCharacterStartsWithUsesTheCharOverload()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        (access.Name.Identifier.ValueText.Equals("StartsWith", StringComparison.Ordinal) ||
                            access.Name.Identifier.ValueText.Equals("EndsWith", StringComparison.Ordinal)))
                    .Where(invocation => invocation.ArgumentList.Arguments.Count == 1 &&
                        invocation.ArgumentList.Arguments[0].Expression is LiteralExpressionSyntax literal &&
                        literal.IsKind(SyntaxKind.StringLiteralExpression) &&
                        literal.Token.ValueText.Length == 1)
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use the char overload of StartsWith/EndsWith for single characters.");
            }
        }

        private static bool EndsWithLowercaseSuffix(string text)
        {
            if (text.Length < 2)
            {
                return false;
            }

            char last = text[text.Length - 1];
            return last is 'l' or 'f' or 'd' or 'm' or 'u' && text.StartsWith("0x", StringComparison.Ordinal) is false &&
                char.IsDigit(text[text.Length - 2]);
        }

        private static bool IsFloatingLiteral(ExpressionSyntax expression)
            => expression is LiteralExpressionSyntax literal &&
                (literal.IsKind(SyntaxKind.NumericLiteralExpression)) &&
                literal.Token.ValueText.Any(character => character is '.' or 'e' or 'E');

        private static bool IsConstant(FieldDeclarationSyntax field)
            => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword));

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
