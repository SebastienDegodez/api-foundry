package io.github.qa.foundry.architecture;

import com.tngtech.archunit.core.domain.JavaClasses;
import com.tngtech.archunit.core.importer.ClassFileImporter;
import com.tngtech.archunit.lang.ArchRule;
import java.security.SecureRandom;
import java.util.Random;
import java.util.SplittableRandom;
import java.util.concurrent.ThreadLocalRandom;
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
   void theCoreDrawsOnlyThroughTheDrawSourcePort() {
      ArchRule rule = noClasses().that()
            .resideInAnyPackage("io.github.qa.foundry.domain..", "io.github.qa.foundry.application..").should()
            .dependOnClassesThat()
            .belongToAnyOf(Random.class, ThreadLocalRandom.class, SplittableRandom.class, SecureRandom.class).orShould()
            .dependOnClassesThat().resideInAPackage("java.util.random..").orShould().callMethod(Math.class, "random")
            .orShould().callMethod(StrictMath.class, "random")
            .as("tirage interdit : domaine ou cas d'usage → générateur aléatoire de la plateforme (port DrawSource)");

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
