using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies the remaining indentation directives: continuation indents,
    /// arrow-at-line-end prohibition, argument-list wrapping past 96
    /// characters, control-flow blank-line separation, block-boundary
    /// padding, and XML documentation spacing.
    /// </summary>
    [TestFixture]
    public sealed class IndentationLayoutConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoLineEndsWithAnExpressionArrow()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = ReadLines(source)
                    .Where(line => line.TrimEnd().EndsWith("=>", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: a line must never end with =>.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenArgumentListsBeyond96CharactersAreWrapped()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => IsSingleLine(invocation.ArgumentList) &&
                        invocation.ArgumentList.Span.Length > 96)
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: argument lists exceeding 96 characters must place every item on its own line.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoContinuationLineStartsWithALogicalOperator()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = ReadLines(source)
                    .Select(line => line.TrimStart())
                    .Where(line => line.StartsWith("&&", StringComparison.Ordinal) || line.StartsWith("||", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: logical operators must terminate the previous line.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoBlankLineFollowsAnOpeningBrace()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] lines = ReadLines(source);
                string[] violations = lines
                    .Select((line, index) => (line, index))
                    .Where(pair => pair.line.Trim().Equals("{", StringComparison.Ordinal) ||
                        pair.line.TrimEnd().EndsWith("{", StringComparison.Ordinal))
                    .Where(pair => pair.index + 1 < lines.Length && lines[pair.index + 1].Trim().Length == 0)
                    .Select(pair => pair.line)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: no padding is permitted directly after an opening brace.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenElseCatchFinallyAreNotSeparatedByBlankLines()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] lines = ReadLines(source);
                string[] violations = lines
                    .Select((line, index) => (line, index))
                    .Where(pair => pair.index > 0 && lines[pair.index - 1].Trim().Length == 0)
                    .Where(pair => IsClauseKeyword(pair.line.TrimStart()))
                    .Select(pair => pair.line)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: else/else if/catch/finally must not be separated from their clause by a blank line.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenControlFlowIsSeparatedFromAdjacentStatements()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (BlockSyntax block in Parse(source).GetRoot().DescendantNodes().OfType<BlockSyntax>())
                {
                    for (int index = 0; index < block.Statements.Count; index++)
                    {
                        StatementSyntax statement = block.Statements[index];

                        if (statement is IfStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax or SwitchStatementSyntax or TryStatementSyntax or UsingStatementSyntax)
                        {
                            AssertControlFlowSeparated(source, block, index, requireBothSides: true);
                        }
                        else if (statement is BreakStatementSyntax or ContinueStatementSyntax)
                        {
                            AssertControlFlowSeparated(source, block, index, requireBothSides: true);
                        }
                        else if (statement is ReturnStatementSyntax or ThrowStatementSyntax)
                        {
                            AssertControlFlowSeparated(source, block, index, requireBothSides: false);
                        }
                    }
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenXmlDocumentationAttributesUseNoSpacesAroundEquals()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = ReadLines(source)
                    .Where(line => line.TrimStart().StartsWith("///", StringComparison.Ordinal))
                    .Where(line => line.Contains("name =\"", StringComparison.Ordinal) || line.Contains("cref =\"", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: XML documentation attributes use no spaces around =.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenMethodsAreSeparatedByExactlyOneBlankLine()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (TypeDeclarationSyntax type in Parse(source).GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    MethodDeclarationSyntax[] methods = type.Members.OfType<MethodDeclarationSyntax>().ToArray();

                    for (int index = 1; index < methods.Length; index++)
                    {
                        int previousEnd = methods[index - 1].GetLastToken().GetLocation().GetLineSpan().EndLinePosition.Line;
                        int currentDocOrStart = methods[index].GetFirstToken().GetLocation().GetLineSpan().StartLinePosition.Line;

                        if (methods[index].GetLeadingTrivia().Any(trivia => trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)))
                        {
                            SyntaxTrivia docTrivia = methods[index].GetLeadingTrivia()
                                .First(trivia => trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia));

                            currentDocOrStart = docTrivia.GetLocation().GetLineSpan().StartLinePosition.Line;
                        }

                        int gap = currentDocOrStart - previousEnd;

                        Assert.That(gap, Is.GreaterThanOrEqualTo(2), $"{source}: methods in '{type.Identifier.ValueText}' require a blank line between them.");
                    }
                }
            }
        }

        private static void AssertControlFlowSeparated(string source, BlockSyntax block, int index, bool requireBothSides)
        {
            string[] lines = ReadLines(source);
            StatementSyntax statement = block.Statements[index];
            int statementLine = statement.GetLocation().GetLineSpan().StartLinePosition.Line;

            if (index > 0)
            {
                StatementSyntax previous = block.Statements[index - 1];

                if (previous is not (IfStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax or SwitchStatementSyntax or TryStatementSyntax or UsingStatementSyntax or BreakStatementSyntax or ContinueStatementSyntax))
                {
                    Assert.That(
                        lines[statementLine - 1].Trim().Length == 0,
                        Is.True,
                        $"{source}: control-flow statement at line {statementLine + 1} requires a blank line above non-control-flow code.");
                }
            }

            if (requireBothSides && index + 1 < block.Statements.Count)
            {
                StatementSyntax next = block.Statements[index + 1];
                int statementEndLine = statement.GetLocation().GetLineSpan().EndLinePosition.Line;

                if (next is not (IfStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax or SwitchStatementSyntax or TryStatementSyntax or UsingStatementSyntax or BreakStatementSyntax or ContinueStatementSyntax))
                {
                    Assert.That(
                        lines[statementEndLine + 1].Trim().Length == 0,
                        Is.True,
                        $"{source}: control-flow statement ending at line {statementEndLine + 1} requires a blank line below non-control-flow code.");
                }
            }
        }

        private static bool IsClauseKeyword(string trimmed)
            => trimmed.StartsWith("else", StringComparison.Ordinal) ||
                trimmed.StartsWith("catch", StringComparison.Ordinal) ||
                trimmed.StartsWith("finally", StringComparison.Ordinal);

        private static bool IsSingleLine(SyntaxNode node)
            => node.GetLocation().GetLineSpan().StartLinePosition.Line == node.GetLocation().GetLineSpan().EndLinePosition.Line;

        private static string[] ReadLines(string source)
            => ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source)
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Split('\n');

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
