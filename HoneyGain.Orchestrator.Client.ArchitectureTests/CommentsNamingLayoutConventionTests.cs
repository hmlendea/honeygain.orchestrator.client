using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies comment, layout, and remaining naming directives from the
    /// naming-and-layout and naming catalogues.
    /// </summary>
    [TestFixture]
    public sealed class CommentsNamingLayoutConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoTodoOrFixmeCommentExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxTree tree = Parse(source);
                string[] violations = tree.GetRoot()
                    .DescendantTrivia()
                    .Where(trivia => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                    .Where(trivia => trivia.ToString().Contains("TODO", StringComparison.Ordinal) ||
                        trivia.ToString().Contains("FIXME", StringComparison.Ordinal))
                    .Select(trivia => trivia.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: resolve TODO/FIXME comments; record outstanding work in the issue tracker.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoEmptyCommentExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantTrivia()
                    .Where(trivia => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
                    .Where(trivia => trivia.ToString().Trim().Equals("//", StringComparison.Ordinal) ||
                        trivia.ToString().Trim().Equals("/* */", StringComparison.Ordinal))
                    .Select(trivia => trivia.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: comments without text are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoCommentedOutCodeExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source)
                    .Replace("\r\n", "\n", StringComparison.Ordinal)
                    .Split('\n')
                    .Select(line => line.Trim())
                    .Where(line => line.StartsWith("//", StringComparison.Ordinal))
                    .Where(line => line.Contains("(", StringComparison.Ordinal) && line.Contains(";", StringComparison.Ordinal) &&
                        !line.StartsWith("///", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: commented-out code must be deleted; version control retains history.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoBareNestedBlockExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BlockSyntax>()
                    .Where(block => block.Parent is BlockSyntax)
                    .Select(block => block.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: nest a bare block is forbidden; extract a method instead.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenAsyncAndAwaitAreNotIdentifiers()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<IdentifierNameSyntax>()
                    .Select(identifier => identifier.Identifier.ValueText)
                    .Where(name => name.Equals("async", StringComparison.Ordinal) || name.Equals("await", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: async and await must not be used as identifiers.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenAllTypesAreInsideANamedNamespace()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                string[] violations = root.DescendantNodes()
                    .OfType<BaseTypeDeclarationSyntax>()
                    .Where(type => type.Parent is CompilationUnitSyntax)
                    .Select(type => type.Identifier.ValueText)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: every type must be declared within a named namespace.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenSuffixTypesDeriveFromTheirBase()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (ClassDeclarationSyntax type in Parse(source).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    (string suffix, string baseName)[] expectations =
                    [
                        ("Attribute", "Attribute"),
                        ("Exception", "Exception"),
                        ("EventArgs", "EventArgs")
                    ];

                    foreach ((string suffix, string baseName) expectation in expectations)
                    {
                        if (!type.Identifier.ValueText.EndsWith(expectation.suffix, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        bool derives = type.BaseList?.Types
                            .Any(baseType => baseType.Type.ToString().Contains(expectation.baseName, StringComparison.Ordinal)) == true;

                        Assert.That(derives, Is.True, $"{source}: '{type.Identifier.ValueText}' must derive from {expectation.baseName}.");
                    }
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoRedundantParenthesesEncloseWholeExpression()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ParenthesizedExpressionSyntax>()
                    .Where(expression => expression.Expression is ParenthesizedExpressionSyntax)
                    .Select(expression => expression.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: doubled redundant parentheses are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoStrayEmptyStatementExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<EmptyStatementSyntax>()
                    .Select(statement => statement.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: stray semicolons forming no-op statements are forbidden.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
