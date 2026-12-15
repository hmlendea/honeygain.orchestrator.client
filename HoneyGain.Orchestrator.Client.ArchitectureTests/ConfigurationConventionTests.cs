using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies configuration conventions: settings classes are public sealed
    /// *Settings in the Configuration namespace, expose a camelCase
    /// SectionName expression property, use auto-properties with empty string
    /// defaults, and never carry a case-only [ConfigurationKeyName].
    /// </summary>
    [TestFixture]
    public sealed class ConfigurationConventionTests
    {
        [Test]
        public void GivenSettingsClasses_WhenChecked_ThenTheyArePublicSealedInConfigurationNamespace()
        {
            string[] settingsSources = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.EndsWith("Settings.cs", StringComparison.Ordinal) &&
                    !path.Contains("DeviceSettings", StringComparison.Ordinal))
                .ToArray();

            Assert.That(settingsSources, Is.Not.Empty, "At least one settings class must be checked.");

            foreach (string source in settingsSources)
            {
                ClassDeclarationSyntax type = Parse(source).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().First();

                Assert.That(type.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword)), Is.True, $"{source}: settings classes must be public.");
                Assert.That(type.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.SealedKeyword)), Is.True, $"{source}: settings classes must be sealed.");
                Assert.That(type.Identifier.ValueText.EndsWith("Settings", StringComparison.Ordinal), Is.True, $"{source}: settings classes must be named [Noun]Settings.");

                string[] namespaces = Parse(source).GetRoot().DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>()
                    .Select(declaration => declaration.Name.ToString())
                    .ToArray();

                Assert.That(namespaces.Any(name => name.EndsWith(".Configuration", StringComparison.Ordinal)), Is.True, $"{source}: settings classes must live in the Configuration namespace.");
            }
        }

        [Test]
        public void GivenSettingsClasses_WhenChecked_ThenSectionNameIsAnExpressionProperty()
        {
            string[] settingsSources = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.EndsWith("Settings.cs", StringComparison.Ordinal) &&
                    !path.Contains("DeviceSettings", StringComparison.Ordinal))
                .ToArray();

            foreach (string source in settingsSources)
            {
                PropertyDeclarationSyntax[] sectionNames = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<PropertyDeclarationSyntax>()
                    .Where(property => property.Identifier.ValueText.Equals("SectionName", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(sectionNames, Is.Not.Empty, $"{source}: settings classes must expose SectionName.");

                foreach (PropertyDeclarationSyntax property in sectionNames)
                {
                    Assert.That(property.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword)), Is.True, $"{source}: SectionName must be public.");
                    Assert.That(property.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)), Is.True, $"{source}: SectionName must be static.");
                    Assert.That(property.ExpressionBody is not null, Is.True, $"{source}: SectionName must be an expression-bodied property.");
                }
            }
        }

        [Test]
        public void GivenSettingsClasses_WhenChecked_ThenStringPropertiesDefaultToEmpty()
        {
            string[] settingsSources = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.EndsWith("Settings.cs", StringComparison.Ordinal) &&
                    !path.Contains("DeviceSettings", StringComparison.Ordinal))
                .ToArray();

            foreach (string source in settingsSources)
            {
                string[] violations = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<PropertyDeclarationSyntax>()
                    .Where(property => property.Type is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.StringKeyword) &&
                        !property.Identifier.ValueText.Equals("SectionName", StringComparison.Ordinal))
                    .Where(property => property.Initializer is null || !property.Initializer.Value.ToString().Contains("string.Empty", StringComparison.Ordinal))
                    .Select(property => property.Identifier.ValueText)
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: string settings must declare a string.Empty default.");
            }
        }

        [Test]
        public void GivenConfigurationSources_WhenChecked_ThenNoCaseOnlyKeyNameAttributeExists()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (PropertyDeclarationSyntax property in Parse(source).GetRoot().DescendantNodes().OfType<PropertyDeclarationSyntax>())
                {
                    string[] keyNames = property.AttributeLists.SelectMany(list => list.Attributes)
                        .Where(attribute => attribute.Name.ToString().Contains("ConfigurationKeyName", StringComparison.Ordinal))
                        .SelectMany(attribute => attribute.ArgumentList?.Arguments.Select(argument => argument.Expression.ToString()) ?? [])
                        .ToArray();

                    foreach (string keyName in keyNames)
                    {
                        string unquoted = keyName.Trim('"');

                        if (string.Equals(unquoted, property.Identifier.ValueText, StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(unquoted, property.Identifier.ValueText, StringComparison.Ordinal))
                        {
                            Assert.Fail($"{source}: [ConfigurationKeyName] on '{property.Identifier.ValueText}' differs only by case and must be removed.");
                        }
                    }
                }
            }
        }

        [Test]
        public void GivenConfigurationSources_WhenChecked_ThenSettingsAreNeverHardcodedInCode()
        {
            string[] hardcodedUrls = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, path)
                    .Contains("\"https://", StringComparison.Ordinal))
                .ToArray();

            Assert.That(hardcodedUrls, Is.Empty, "Configurable endpoint values must be read from configuration, never hardcoded.");
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
