using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies concurrency and async conventions from the
    /// concurrency-and-async catalogue beyond the existing cancellation checks.
    /// </summary>
    [TestFixture]
    public sealed class ConcurrencyAsyncConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoThreadSuspendResumeIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                string[] forbidden = [".Suspend(", ".Resume(", "Thread.Suspend", "Thread.Resume"];

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: synchronise with Monitor or tasks, never Thread.Suspend/Resume.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoBlockingAsyncAccessIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                string[] forbidden = [".Result", ".Wait(", "GetAwaiter().GetResult()"];

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: await asynchronous operations instead of blocking on them.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoLockOnExternallyReachableObjectExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<LockStatementSyntax>()
                    .Where(statement => statement.Expression is ThisExpressionSyntax ||
                        statement.Expression is TypeOfExpressionSyntax ||
                        statement.Expression is LiteralExpressionSyntax)
                    .Select(statement => statement.Expression.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: lock only on a dedicated private readonly object.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoTaskReturningMethodReturnsNull()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ReturnStatementSyntax>()
                    .Where(statement => statement.Expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.NullLiteralExpression))
                    .Where(statement => statement.Ancestors().OfType<MethodDeclarationSyntax>().Any(method =>
                        !method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.AsyncKeyword)) &&
                        method.ReturnType.ToString().StartsWith("Task", StringComparison.Ordinal)))
                    .Select(statement => statement.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: return Task.CompletedTask or Task.FromResult(...) instead of null.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenAsyncMethodsAreNotDeclaredAsyncVoidExceptHandlers()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.AsyncKeyword)))
                    .Where(method => method.ReturnType is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.VoidKeyword))
                    .Where(method => method.Identifier.ValueText.Contains("Handler", StringComparison.Ordinal) is false &&
                        method.Identifier.ValueText.Contains("Click", StringComparison.Ordinal) is false)
                    .Select(method => method.Identifier.ValueText)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: async methods must return Task except event handlers.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenThreadStaticFieldsAreNotInitialisedInline()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<FieldDeclarationSyntax>()
                    .Where(field => field.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("ThreadStatic", StringComparison.Ordinal)))
                    .Where(field => field.Declaration.Variables.Any(variable => variable.Initializer is not null))
                    .SelectMany(field => field.Declaration.Variables.Select(variable => variable.Identifier.ValueText))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: never initialise a [ThreadStatic] field inline.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenSynchronousCounterpartsAreNotCalledFromAsyncMethods()
        {
            string[] syncSuffixes = ["ReadText", "ReadAllText", "WriteAllText", "ReadAllBytes"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.AsyncKeyword)))
                    .SelectMany(method => method.DescendantNodes().OfType<InvocationExpressionSyntax>()
                        .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                            syncSuffixes.Contains(access.Name.Identifier.ValueText, StringComparer.Ordinal))
                        .Select(invocation => invocation.ToString()))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: await the asynchronous counterpart inside async methods.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenBeginInvokeIsNotUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(content.Contains(".BeginInvoke(", StringComparison.Ordinal), Is.False, $"{source}: prefer Task.Run over BeginInvoke/EndInvoke.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
