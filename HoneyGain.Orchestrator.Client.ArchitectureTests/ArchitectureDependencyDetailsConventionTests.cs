using System;
using System.Linq;

using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.NUnit;

using NUnit.Framework;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace HoneyGain.Orchestrator.Client.ArchitectureTests
{
    /// <summary>
    /// Verifies encoded-dependency and cycle conventions from the
    /// architecture-testing skill beyond the existing boundary fixture.
    /// </summary>
    [TestFixture]
    public sealed class ArchitectureDependencyDetailsConventionTests
    {
        [Test]
        public void GivenCoreAssembly_WhenInspected_ThenNoTypeDependsOnItselfThroughAnother()
        {
            ProductionArchitecture.AssertTypesExist(ProductionArchitecture.CoreTypes, "core production");

            Types().That().Are(ProductionArchitecture.CoreTypes)
                .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(@"^HoneyGain\.Orchestrator\.Client\.ArchitectureTests"))
                .Because("production code must never depend on test code")
                .Check(ProductionArchitecture.CoreModel);

            Types().That().Are(ProductionArchitecture.CoreTypes)
                .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(@"^HoneyGain\.Orchestrator\.Client\.IntegrationTests"))
                .Because("production code must never depend on integration-test code")
                .Check(ProductionArchitecture.CoreModel);

            Types().That().Are(ProductionArchitecture.CoreTypes)
                .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(@"^HoneyGain\.Orchestrator\.Client\.UnitTests"))
                .Because("production code must never depend on unit-test code")
                .Check(ProductionArchitecture.CoreModel);
        }

        [Test]
        public void GivenCoreAssembly_WhenInspected_ThenLoggingTypesDoNotDependOnServiceLayer()
        {
            Types().That().Are(ProductionArchitecture.CoreTypes)
                .And().ResideInNamespace(@"HoneyGain.Orchestrator.Client.Logging")
                .Should().NotDependOnAny(Types().That().ResideInNamespace(@"HoneyGain.Orchestrator.Client.Service")
                    .Or().ResideInNamespace(@"HoneyGain.Orchestrator.Client.Service.Mapping"))
                .Because("the logging models are leaves and must not reach into the service layer")
                .Check(ProductionArchitecture.CoreModel);
        }

        [Test]
        public void GivenCoreAssembly_WhenInspected_ThenConfigurationTypesDoNotDependOnService()
        {
            Types().That().Are(ProductionArchitecture.CoreTypes)
                .And().ResideInNamespace(@"HoneyGain.Orchestrator.Client.Configuration")
                .Should().NotDependOnAny(Types().That().ResideInNamespace(@"HoneyGain.Orchestrator.Client.Service"))
                .Because("configuration is read by the service, not the other way round")
                .Check(ProductionArchitecture.CoreModel);
        }

        [Test]
        public void GivenCoreAssembly_WhenInspected_ThenEveryNamespaceContainsAtLeastOneType()
        {
            string[] namespaces = ProductionArchitecture.CoreAssembly.GetTypes()
                .Select(type => type.Namespace)
                .Where(namespaceName => namespaceName is not null)
                .Select(namespaceName => namespaceName!)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            Assert.That(namespaces, Is.Not.Empty, "The core assembly must declare namespaces.");

            Type[] types = ProductionArchitecture.CoreAssembly.GetTypes();

            string[] emptyNamespaces = namespaces
                .Where(namespaceName => types.All(type => !string.Equals(type.Namespace, namespaceName, StringComparison.Ordinal)))
                .ToArray();

            Assert.That(emptyNamespaces, Is.Empty, "Namespaces containing no types must be deleted.");
        }

        [Test]
        public void GivenCoreAssembly_WhenInspected_ThenAssembliesHaveDeclaredVersions()
        {
            string version = ProductionArchitecture.CoreAssembly.GetName().Version?.ToString() ?? string.Empty;

            Assert.That(version, Is.Not.Empty, "The production assembly must declare a version.");
        }

        [Test]
        public void GivenCoreAssembly_WhenInspected_ThenNoTypeDerivesFromOutdatedBases()
        {
            string[] outdatedBases =
            [
                "ApplicationException",
                "XmlDocument",
                "CollectionBase",
                "DictionaryBase",
                "Queue",
                "ReadOnlyCollectionBase",
                "SortedList",
                "Stack"
            ];

            string[] violations = ProductionArchitecture.CoreAssembly.GetTypes()
                .Where(type => type.BaseType is not null && outdatedBases.Contains(type.BaseType.Name, StringComparer.Ordinal))
                .Select(type => type.Name)
                .ToArray();

            Assert.That(violations, Is.Empty, "Externally visible types must not extend outdated base types; use Exception and generic collections.");
        }
    }
}
