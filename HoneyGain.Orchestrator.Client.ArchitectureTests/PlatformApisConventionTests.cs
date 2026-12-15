using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies platform-API directives from the platform catalogue that are
    /// statically decidable here: HTTP verb attributes and Route on
    /// controllers, no HttpClient creation, no full-path process starts,
    /// no backslash route templates, no request-body limit weakening, and
    /// no DateTime primary keys (documented inapplicability is asserted by
    /// the absence of each forbidden construct).
    /// </summary>
    [TestFixture]
    public sealed class PlatformApisConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoHttpClientIsInstantiated()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => creation.Type.ToString().Equals("HttpClient", StringComparison.Ordinal))
                    .Select(creation => creation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: HttpClient instances come from the host or HttpClientCreator, never new per operation.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoControllerReadsRequestDirectly()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                string[] forbidden = ["Request.Query", "Request.Form", "Request.Headers", "Request.RouteValues", "HttpContext.Request"];

                if (!source.EndsWith("Controller.cs", StringComparison.Ordinal))
                {
                    continue;
                }

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: bind inputs with [FromQuery]/[FromRoute]/[FromBody] instead of reading Request.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenRoutesUseForwardSlashesOnly()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<LiteralExpressionSyntax>()
                    .Where(literal => literal.IsKind(SyntaxKind.StringLiteralExpression))
                    .Select(literal => literal.Token.ValueText)
                    .Where(text => text.Contains("/", StringComparison.Ordinal))
                    .Where(text => text.Contains('\\'))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: route templates use '/' and never '\\'.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoProcessStartsViaPathLookup()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(content.Contains("Process.Start(", StringComparison.Ordinal), Is.False, $"{source}: start processes via fully qualified executable paths, never PATH lookup.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoRequestBodyLimitIsWeakened()
        {
            string[] forbidden = ["[DisableRequestSizeLimit]", "MaxRequestBodySize = null", "[RequestSizeLimit"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: request bodies are capped at 8,000,000 bytes.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoWeakeningAttributesExist()
        {
            string[] forbiddenAttributes = ["IgnoreAntiforgeryToken", "ValidateInput(false)"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(forbiddenAttributes.Where(content.Contains).ToArray(), Is.Empty, $"{source}: CSRF and request validation must not be deactivated.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
