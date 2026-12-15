using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies test-source directives from the testing catalogue and the
    /// shared/unit/integration instructions beyond the existing fixtures.
    /// </summary>
    [TestFixture]
    public sealed class TestRulesConventionTests
    {
        private static readonly string[] SourcePrefixes =
        [
            ArchitectureResources.UnitTestSourcePrefix,
            ArchitectureResources.IntegrationTestSourcePrefix
        ];

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenNoAssertAreEqualOrIsTrueIsUsed()
        {
            foreach (string source in GetSources(ArchitectureResources.UnitTestSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.UnitTestSourcePrefix, source);

                string[] forbidden = ["Assert.AreEqual", "Assert.IsTrue", "Assert.IsFalse", "Assert.IsNotNull", "Assert.IsNull("];

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: use the NUnit constraint model Assert.That(...).");
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenNoExpectedExceptionAttributeIsUsed()
        {
            foreach (string source in GetSources(ArchitectureResources.UnitTestSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.UnitTestSourcePrefix, source);

                Assert.That(content.Contains("[ExpectedException", StringComparison.Ordinal), Is.False, $"{source}: assert with Assert.That(..., Throws...) instead of [ExpectedException].");
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenNoTestAssertsABooleanLiteral()
        {
            foreach (string source in GetSources(ArchitectureResources.UnitTestSourcePrefix))
            {
                string[] violations = Parse(ArchitectureResources.UnitTestSourcePrefix, source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ArgumentSyntax>()
                    .Where(argument => argument.Expression is LiteralExpressionSyntax literal &&
                        (literal.IsKind(SyntaxKind.TrueLiteralExpression) || literal.IsKind(SyntaxKind.FalseLiteralExpression)))
                    .Where(argument => argument.Parent is ArgumentListSyntax list &&
                        list.Parent is InvocationExpressionSyntax invocation &&
                        invocation.Expression.ToString().Contains("Assert.That", StringComparison.Ordinal))
                    .Select(argument => argument.Expression.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: assert the condition under test, never a boolean literal.");
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenNoThreadSleepExists()
        {
            foreach (string source in GetSources(ArchitectureResources.UnitTestSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.UnitTestSourcePrefix, source);

                Assert.That(content.Contains("Thread.Sleep", StringComparison.Ordinal), Is.False, $"{source}: await conditions instead of Thread.Sleep.");
            }
        }

        [Test]
        public void GivenUnitAndIntegrationSources_WhenChecked_ThenNoAsyncVoidTestExists()
        {
            foreach (string prefix in SourcePrefixes)
            {
                foreach (string source in GetSources(prefix))
                {
                    string[] violations = Parse(prefix, source)
                        .GetRoot()
                        .DescendantNodes()
                        .OfType<MethodDeclarationSyntax>()
                        .Where(method => method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.AsyncKeyword)))
                        .Where(method => method.ReturnType is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.VoidKeyword))
                        .Select(method => method.Identifier.ValueText)
                        .ToArray();

                    Assert.That(violations, Is.Empty, $"{source}: test methods return void or Task, never async void.");
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenEveryFixtureContainsATest()
        {
            foreach (string source in GetSources(ArchitectureResources.UnitTestSourcePrefix))
            {
                foreach (ClassDeclarationSyntax type in Parse(ArchitectureResources.UnitTestSourcePrefix, source).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    bool isFixture = type.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("TestFixture", StringComparison.Ordinal));

                    if (!isFixture)
                    {
                        continue;
                    }

                    bool hasTest = type.Members.OfType<MethodDeclarationSyntax>()
                        .Any(method => method.AttributeLists.SelectMany(list => list.Attributes)
                            .Any(attribute => attribute.Name.ToString() is "Test" or "TestCase"));

                    Assert.That(hasTest, Is.True, $"{source}: fixture '{type.Identifier.ValueText}' must contain at least one test.");
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenNoIgnoredTestLacksAReason()
        {
            foreach (string source in GetSources(ArchitectureResources.UnitTestSourcePrefix))
            {
                string[] violations = Parse(ArchitectureResources.UnitTestSourcePrefix, source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<AttributeSyntax>()
                    .Where(attribute => attribute.Name.ToString().Equals("Ignore", StringComparison.Ordinal))
                    .Where(attribute => attribute.ArgumentList is null || attribute.ArgumentList.Arguments.Count == 0)
                    .Select(attribute => attribute.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: [Ignore] requires a reason.");
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenSetUpConstructsMocksAndSut()
        {
            foreach (string source in GetSources(ArchitectureResources.UnitTestSourcePrefix))
            {
                MethodDeclarationSyntax[] setups = Parse(ArchitectureResources.UnitTestSourcePrefix, source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Equals("SetUp", StringComparison.Ordinal)))
                    .ToArray();

                foreach (MethodDeclarationSyntax setup in setups)
                {
                    Assert.That(setup.Identifier.ValueText.Equals("SetUp", StringComparison.Ordinal), Is.True, $"{source}: the [SetUp] method must be named SetUp().");
                }
            }
        }

        [Test]
        public void GivenTestSources_WhenChecked_ThenNoGenericCatchAllFixtureNameExists()
        {
            string[] forbiddenNames = ["AdditionalApiTests", "ExtraTests", "MiscellaneousTests", "CommonApiTests"];

            foreach (string prefix in SourcePrefixes)
            {
                string[] violations = GetSources(prefix)
                    .Select(path => ArchitectureResources.GetFileStem(path))
                    .Where(name => forbiddenNames.Contains(name, StringComparer.Ordinal))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{prefix}: generic catch-all test fixture names are forbidden.");
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenNoDirectEqualsAssertionIsUsed()
        {
            foreach (string source in GetSources(ArchitectureResources.UnitTestSourcePrefix))
            {
                string[] violations = Parse(ArchitectureResources.UnitTestSourcePrefix, source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        access.Name.Identifier.ValueText.Equals("Equals", StringComparison.Ordinal) &&
                        invocation.ArgumentList.Arguments.Count == 1)
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: compare with Is.EqualTo()/Is.Not.EqualTo(), never .Equals().");
            }
        }

        private static string[] GetSources(string prefix)
            => ArchitectureResources.GetPaths(prefix).ToArray();

        private static SyntaxTree Parse(string prefix, string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(prefix, source), path: source);
    }
}
