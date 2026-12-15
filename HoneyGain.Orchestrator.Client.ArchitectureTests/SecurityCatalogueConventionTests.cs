using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies the statically decidable directives of the 70-rule C# security
    /// catalogue that LoggingConventionTests and SecurityConventionTests do
    /// not already cover: weak cryptography, insecure deserialisation,
    /// certificate bypass, SQL/NoSQL/dynamic composition, cookie/CORS/CSP
    /// weakening, archive and path handling, random-number misuse, TLS
    /// downgrade, and environment-variable writes.
    /// </summary>
    [TestFixture]
    public sealed class SecurityCatalogueConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoWeakHashOrCipherIdentifierIsPresent()
        {
            string[] forbidden = ["MD5", "SHA1", "RIPEMD160", "DES", "TripleDES", "RC2", "RC4", "Blowfish"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);
                string[] hits = forbidden.Where(token => content.Contains(token, StringComparison.Ordinal)).ToArray();

                Assert.That(hits, Is.Empty, $"{source}: use SHA-256 or above and robust ciphers (AES) for security purposes.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoInsecureDeserialiserIsUsed()
        {
            string[] forbidden = ["BinaryFormatter", "NetDataContractSerializer", "SoapFormatter", "LosFormatter", "ObjectStateFormatter"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: insecure deserialisers are forbidden.");

                bool hasUnsafeTypeNameHandling = content.Contains("TypeNameHandling", StringComparison.Ordinal) &&
                    !content.Contains("TypeNameHandling.None", StringComparison.Ordinal) &&
                    !content.Contains("TypeNameHandling=0", StringComparison.Ordinal);

                Assert.That(hasUnsafeTypeNameHandling, Is.False, $"{source}: Json.NET TypeNameHandling must be None.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenCertificateValidationIsNeverDisabled()
        {
            string[] forbidden =
            [
                "DangerousAcceptAnyServerCertificateValidator",
                "ServerCertificateCustomValidationCallback"
            ];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: never deactivate server certificate validation.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoTlsDowngradeIsConfigured()
        {
            string[] forbidden = ["SslProtocols.None", "SslProtocols.Ssl2", "SecurityProtocolType.Ssl3", "SecurityProtocolType.Tls ", "=(SecurityProtocolType)0"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: TLS 1.2 or later is required.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoSqlOrNoSqlQueryIsComposedFromStrings()
        {
            string[] forbidden = ["CommandText =", "FromSqlRaw(", "ExecuteSqlRaw(", "MongoDB.Driver", "FilterDefinitionBuilder"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: use parameterised queries and typed filter builders.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoDynamicCodeCompilationExists()
        {
            string[] forbidden = ["CSharpCodeProvider", "CSharpCompilation", "Dynamic LINQ", "System.Linq.Dynamic"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: never compile or execute constructed code.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoInsecureRandomForSecretsExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => creation.Type.ToString().Equals("Random", StringComparison.Ordinal))
                    .Select(creation => creation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: use RandomNumberGenerator for security-sensitive values, never System.Random.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoEnvironmentVariableIsWritten()
        {
            string[] forbidden = ["Environment.SetEnvironmentVariable", "SetEnvironmentVariable("];

            foreach (string source in ProductionOrTestSources())
            {
                string content = ReadAny(source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: never set environment variables from user-controlled data.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoCookieOrCorsWeakeningExists()
        {
            string[] forbidden = ["AllowAnyOrigin", "IgnoreAntiforgeryToken", "ValidateInput(false)", "DisableRequestSizeLimit"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: never permit all origins, disable antiforgery, or deactivate request limits.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenUnsafeInlineOrEvalIsAbsentFromPolicies()
        {
            string[] forbidden = ["'unsafe-inline'", "\"unsafe-inline\"", "'unsafe-eval'", "\"unsafe-eval\""];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: Content Security Policies must be restrictive.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenGetTempFileNameIsNotUsed()
        {
            foreach (string source in ProductionOrTestSources())
            {
                string content = ReadAny(source);

                Assert.That(content.Contains("GetTempFileName(", StringComparison.Ordinal), Is.False, $"{source}: use Path.GetRandomFileName() with FileMode.CreateNew.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoEveryoneFilePermissionIsGranted()
        {
            string[] forbidden = ["FileSystemAccessRule", "Everyone", "0777", "UnixFileMode.OtherExecute"];

            foreach (string source in ProductionOrTestSources())
            {
                string content = ReadAny(source);

                string[] hits = forbidden.Where(token => content.Contains(token, StringComparison.Ordinal))
                    .Where(token => !token.Equals("Everyone", StringComparison.Ordinal) || content.Contains("FileSystemAccessRule", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(hits, Is.Empty, $"{source}: apply least privilege to files and directories.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenZipExtractionCapsArePresentWhenExtracting()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                bool extracts = content.Contains("ExtractToDirectory", StringComparison.Ordinal) ||
                    content.Contains("ZipArchive", StringComparison.Ordinal);

                if (!extracts)
                {
                    continue;
                }

                Assert.That(
                    content.Contains("GetFullPath", StringComparison.Ordinal),
                    Is.True,
                    $"{source}: archive extraction must resolve destinations and verify containment (zip slip).");
            }
        }

        [TestCase("PathTraversalJoin")]
        [TestCase("HardcodedAbsolutePath")]
        public void GivenProductionSources_WhenChecked_ThenNoCataloguedPathConstructionExists(string caseName)
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                if (caseName.Equals("HardcodedAbsolutePath", StringComparison.Ordinal))
                {
                    Assert.That(
                        content.Contains("\"C:\\\\", StringComparison.Ordinal) || content.Contains("\"/home/", StringComparison.Ordinal) || content.Contains("\"/root/", StringComparison.Ordinal),
                        Is.False,
                        $"{source}: read paths from configuration instead of hardcoding machine-specific locations.");
                }
                else
                {
                    Assert.That(
                        content.Contains("..", StringComparison.Ordinal) && content.Contains("Path.Combine", StringComparison.Ordinal) &&
                            !content.Contains("GetFullPath", StringComparison.Ordinal),
                        Is.False,
                        $"{source}: canonicalise combined paths and verify containment.");
                }
            }
        }

        private static string[] ProductionOrTestSources()
            => ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Concat(ArchitectureResources.GetPaths(ArchitectureResources.UnitTestSourcePrefix))
                .ToArray();

        private static string ReadAny(string source)
        {
            try
            {
                return ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);
            }
            catch (InvalidOperationException)
            {
                return ArchitectureResources.Read(ArchitectureResources.UnitTestSourcePrefix, source);
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
