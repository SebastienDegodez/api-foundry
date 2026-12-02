package io.github.qa.foundry.architecture;

import com.tngtech.archunit.core.domain.JavaClasses;
import com.tngtech.archunit.core.importer.ClassFileImporter;
import com.tngtech.archunit.lang.ArchRule;
import io.github.qa.foundry.architecture.fixture.ServiceLoaderOutsidePlugin;
import java.util.ServiceLoader;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;

import static com.tngtech.archunit.lang.syntax.ArchRuleDefinition.noClasses;
import static org.junit.jupiter.api.Assertions.assertTrue;

class ArchitectureTest {
   private static final ArchRule SERVICE_LOADER_ONLY_IN_PLUGIN = noClasses().that()
         .resideOutsideOfPackage("io.github.qa.foundry.infrastructure.plugin..").should().dependOnClassesThat()
         .belongToAnyOf(ServiceLoader.class)
         .as("ServiceLoader réservé à infrastructure.plugin : la découverte des algorithmes est un détail technique");

   private static JavaClasses modules;

   @BeforeAll
   static void importModules() {
      modules = new ClassFileImporter().importPackages("io.github.qa.foundry.domain",
            "io.github.qa.foundry.application", "io.github.qa.foundry.infrastructure");
   }

   @Test
   void domainDoesNotDependOnOuterLayersOrQuarkus() {
      ArchRule rule = noClasses().that().resideInAPackage("io.github.qa.foundry.domain..").should()
            .dependOnClassesThat()
            .resideInAnyPackage("io.github.qa.foundry.application..", "io.github.qa.foundry.infrastructure..",
                  "io.github.qa.foundry.app..", "io.github.qa.foundry.cli..", "io.quarkus..")
            .as("dépendance interdite : domaine → adaptateur, cas d'usage ou Quarkus");

      rule.check(modules);
   }

   @Test
   void applicationDoesNotDependOnAdaptersOrFrameworks() {
      ArchRule rule = noClasses().that().resideInAPackage("io.github.qa.foundry.application..").should()
            .dependOnClassesThat()
            .resideInAnyPackage("io.github.qa.foundry.infrastructure..", "io.github.qa.foundry.app..",
                  "io.github.qa.foundry.cli..", "io.quarkus..")
            .as("dépendance interdite : cas d'usage → adaptateur, point d'entrée ou Quarkus");

      rule.check(modules);
   }

   @Test
   void infrastructureDoesNotDependOnEntryPoints() {
      ArchRule rule = noClasses().that().resideInAPackage("io.github.qa.foundry.infrastructure..").should()
            .dependOnClassesThat().resideInAnyPackage("io.github.qa.foundry.app..", "io.github.qa.foundry.cli..")
            .as("dépendance interdite : infrastructure → point d'entrée");

      rule.check(modules);
   }

   @Test
   void serviceLoaderIsUsedOnlyInInfrastructurePlugin() {
      SERVICE_LOADER_ONLY_IN_PLUGIN.check(modules);
   }

   @Test
   void serviceLoaderRuleFailsOnAClassOutsideInfrastructurePlugin() {
      JavaClasses counterExample = new ClassFileImporter().importClasses(ServiceLoaderOutsidePlugin.class);

      assertTrue(SERVICE_LOADER_ONLY_IN_PLUGIN.evaluate(counterExample).hasViolation());
   }
}
