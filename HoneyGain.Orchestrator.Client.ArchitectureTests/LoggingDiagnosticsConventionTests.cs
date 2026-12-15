using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies logging-diagnostics conventions: logger naming, Trace misuse,
    /// and interpolated logging templates, complementing LoggingConventionTests.
    /// </summary>
    [TestFixture]
    public sealed class LoggingDiagnosticsConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoTraceWriteIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                string[] forbidden = ["Trace.Write(", "Trace.WriteLine(", "Debug.Write(", "Debug.WriteLine("];

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: use a structured logger instead of Trace/Debug writes.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenLoggerIdentifiersFollowTheNamingForm()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<VariableDeclaratorSyntax>()
                    .Where(variable => IsLoggerLike(variable.Identifier.ValueText) && !IsValidLoggerName(variable.Identifier.ValueText))
                    .Select(variable => variable.Identifier.ValueText)
                    .ToArray();

                string[] fieldViolations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<FieldDeclarationSyntax>()
                    .SelectMany(field => field.Declaration.Variables.Select(variable => variable.Identifier.ValueText))
                    .Where(name => IsLoggerLike(name) && !IsValidLoggerName(name))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: logger locals must be named logger/log/Logger.");
                Assert.That(fieldViolations, Is.Empty, $"{source}: logger fields must be named logger/log/Logger without underscore prefix.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenLoggingCallsDoNotInterpolateTheirMessage()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Name.Identifier.ValueText is "Info" or "Warn" or "Warning" or "Error" or "Debug" or "Fatal")
                    .Where(invocation => invocation.ArgumentList.Arguments.Any(argument => argument.Expression is InterpolatedStringExpressionSyntax))
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use constant message templates with structured LogInfoKey values, never interpolation.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenDebugAssertReceivesNoMutatingCall()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression.ToString().Contains("Assert", StringComparison.Ordinal))
                    .Where(invocation => invocation.ArgumentList.Arguments.Any(argument => argument.Expression.DescendantNodes().OfType<InvocationExpressionSyntax>().Any()))
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: Debug.Assert arguments must not mutate state.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenLoggingVolumePerBlockIsWithinBudget()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (BlockSyntax block in Parse(source).GetRoot().DescendantNodes().OfType<BlockSyntax>())
                {
                    foreach (string level in new[] { "Debug", "Info" })
                    {
                        int count = block.Statements.Count(statement => statement.DescendantNodes().OfType<InvocationExpressionSyntax>()
                            .Any(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                                access.Name.Identifier.ValueText.Equals(level, StringComparison.Ordinal)));

                        int limit = level.Equals("Debug", StringComparison.Ordinal) ? 4 : 2;

                        Assert.That(count <= limit, Is.True, $"{source}: at most {limit} {level} logging calls per code block.");
                    }
                }
            }
        }

        private static bool IsLoggerLike(string name)
            => name.Contains("logger", StringComparison.OrdinalIgnoreCase) || name.Equals("log", StringComparison.OrdinalIgnoreCase);

        private static bool IsValidLoggerName(string name)
            => name.Equals("log", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("logger", StringComparison.OrdinalIgnoreCase);

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
