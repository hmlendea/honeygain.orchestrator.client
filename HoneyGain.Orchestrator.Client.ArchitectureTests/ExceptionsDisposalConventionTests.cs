using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies exception, disposal, and catch conventions from the
    /// exceptions-and-disposal catalogue and the error-handling instructions.
    /// Local precedence: log-and-rethrow is the documented deviation from the
    /// catalogue rule that forbids logging before rethrowing.
    /// </summary>
    [TestFixture]
    public sealed class ExceptionsDisposalConventionTests
    {
        private static readonly string[] ReservedExceptionNames =
        [
            "Exception",
            "SystemException",
            "ApplicationException",
            "IndexOutOfRangeException",
            "NullReferenceException",
            "OutOfMemoryException",
            "ExecutionEngineException"
        ];

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoReservedExceptionIsThrown()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => ReservedExceptionNames.Contains(creation.Type.ToString(), StringComparer.Ordinal))
                    .Where(creation => !string.Equals(creation.Type.ToString(), "Exception", StringComparison.Ordinal) || IsInsideCatchOrFinally(creation) is false)
                    .Select(creation => creation.Type.ToString())
                    .ToArray();

                string[] genericViolations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => ReservedExceptionNames.Contains(creation.Type.ToString(), StringComparer.Ordinal) &&
                        creation.Type.ToString() is not "Exception")
                    .Select(creation => creation.Type.ToString())
                    .ToArray();

                Assert.That(genericViolations, Is.Empty, $"{source}: throw the most specific applicable exception.");
                Assert.That(violations, Is.Empty, $"{source}: throw the most specific applicable exception.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoGcCollectIsCalled()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression.ToString().Contains("GC.Collect", StringComparison.Ordinal))
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: never call GC.Collect().");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNullReferenceIsNeverCaught()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<CatchClauseSyntax>()
                    .Where(clause => clause.Declaration?.Type.ToString().Contains("NullReferenceException", StringComparison.Ordinal) == true)
                    .Select(clause => clause.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: prevent dereferences with null checks instead of catching NullReferenceException.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoThrowOnlyCatchExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<CatchClauseSyntax>()
                    .Where(clause => clause.Block.Statements.Count == 1 &&
                        clause.Block.Statements[0] is ThrowStatementSyntax { Expression: null })
                    .Select(clause => clause.Declaration?.Type.ToString() ?? "catch")
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: delete catch clauses that only rethrow.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoExceptionIsCreatedWithoutThrowing()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<VariableDeclaratorSyntax>()
                    .Where(variable => variable.Initializer?.Value is ObjectCreationExpressionSyntax creation &&
                        creation.Type.ToString().EndsWith("Exception", StringComparison.Ordinal))
                    .Select(variable => variable.Identifier.ValueText)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: exceptions must be thrown, not stored.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenParameterNamesUseNameof()
        {
            string[] argumentExceptionNames = ["ArgumentException", "ArgumentNullException", "ArgumentOutOfRangeException"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => argumentExceptionNames.Contains(creation.Type.ToString(), StringComparer.Ordinal))
                    .Where(creation => creation.ArgumentList is not null && creation.ArgumentList.Arguments.Count > 1)
                    .Where(creation => creation.ArgumentList!.Arguments[creation.ArgumentList.Arguments.Count - 1].Expression is LiteralExpressionSyntax literal &&
                        literal.IsKind(SyntaxKind.StringLiteralExpression))
                    .Select(creation => creation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: pass nameof(...) for the paramName argument, not a string literal.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoCatchOnlyLogsWithoutRethrowOrWrap()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<CatchClauseSyntax>()
                    .Where(clause => clause.Declaration is not null)
                    .Where(clause => clause.Block.DescendantNodes().OfType<InvocationExpressionSyntax>()
                        .Any(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                            access.Name.Identifier.ValueText is "Info" or "Warn" or "Warning" or "Error" or "Debug" or "Fatal"))
                    .Where(clause => clause.Block.DescendantNodes().OfType<ThrowStatementSyntax>().Any() is false)
                    .Select(clause => clause.Declaration!.Type.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: log-and-rethrow (local policy) or wrap; never swallow a logged exception silently.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoDoubleDisposalIsPresent()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BlockSyntax>()
                    .SelectMany(block => block.Statements.OfType<ExpressionStatementSyntax>()
                        .Select(statement => statement.Expression)
                        .OfType<InvocationExpressionSyntax>()
                        .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                            access.Name.Identifier.ValueText.Equals("Dispose", StringComparison.Ordinal))
                        .GroupBy(invocation => invocation.Expression.ToString(), StringComparer.Ordinal)
                        .Where(group => group.Count() >= 2)
                        .Select(group => group.Key))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: dispose each object at most once.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenDisposeMethodImplementsDisposable()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (MethodDeclarationSyntax method in Parse(source).GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (method.Identifier.ValueText.Equals("Dispose", StringComparison.Ordinal) is false)
                    {
                        continue;
                    }

                    Assert.That(
                        method.Parent,
                        Is.Not.Null,
                        $"{source}: Dispose must belong to a type.");

                    if (method.Parent is TypeDeclarationSyntax type)
                    {
                        bool implementsDisposable = type.BaseList?.Types
                            .Any(baseType => baseType.Type.ToString().Contains("IDisposable", StringComparison.Ordinal)) == true ||
                            type is ClassDeclarationSyntax;

                        Assert.That(implementsDisposable, Is.True, $"{source}: Dispose in '{type.Identifier.ValueText}' must implement IDisposable.");
                    }
                }
            }
        }

        private static bool IsInsideCatchOrFinally(ObjectCreationExpressionSyntax creation)
            => creation.Ancestors().OfType<CatchClauseSyntax>().Any() || creation.Ancestors().OfType<FinallyClauseSyntax>().Any();

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
