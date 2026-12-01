package io.github.qa.foundry.architecture;

import com.tngtech.archunit.core.domain.JavaClasses;
import com.tngtech.archunit.core.importer.ClassFileImporter;
import com.tngtech.archunit.lang.ArchRule;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;

import static com.tngtech.archunit.lang.syntax.ArchRuleDefinition.noClasses;

class ArchitectureTest {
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
}
