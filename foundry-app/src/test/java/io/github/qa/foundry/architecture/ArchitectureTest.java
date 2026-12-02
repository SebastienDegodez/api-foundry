package io.github.qa.foundry.architecture;

import com.tngtech.archunit.core.domain.JavaClasses;
import com.tngtech.archunit.core.importer.ClassFileImporter;
import com.tngtech.archunit.lang.ArchRule;
import io.github.qa.foundry.architecture.fixture.ServiceLoaderOutsidePlugin;
import java.util.ServiceLoader;
import java.security.SecureRandom;
import java.util.Random;
import java.util.SplittableRandom;
import java.util.concurrent.ThreadLocalRandom;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;
import java.text.MessageFormat;
import java.util.ResourceBundle;

import static com.tngtech.archunit.lang.syntax.ArchRuleDefinition.noClasses;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.junit.jupiter.api.Assertions.assertThrows;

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

   @Test
   void serviceLoaderIsUsedOnlyInInfrastructurePlugin() {
      SERVICE_LOADER_ONLY_IN_PLUGIN.check(modules);
   }

   @Test
   void serviceLoaderRuleFailsOnAClassOutsideInfrastructurePlugin() {
      JavaClasses counterExample = new ClassFileImporter().importClasses(ServiceLoaderOutsidePlugin.class);

      assertTrue(SERVICE_LOADER_ONLY_IN_PLUGIN.evaluate(counterExample).hasViolation());
   }

   @Test
   void coreFormatsNoUserFacingText() {
      coreFormatsNoText("io.github.qa.foundry.domain..", "io.github.qa.foundry.application..").check(modules);
   }

   @Test
   void coreFormatsNoUserFacingTextFailsOnACoreClassThatPicksAMessage() {
      JavaClasses counterExample = new ClassFileImporter().importClasses(PicksAMessage.class);

      assertThrows(AssertionError.class,
            () -> coreFormatsNoText("io.github.qa.foundry.architecture..").check(counterExample));
   }

   /**
    * E1.21: the core returns a reason and its parameters; only an entry point
    * picks a message file and formats the text.
    */
   private static ArchRule coreFormatsNoText(String... corePackages) {
      return noClasses().that().resideInAnyPackage(corePackages).should().dependOnClassesThat()
            .belongToAnyOf(ResourceBundle.class, MessageFormat.class)
            .as("texte interdit dans le cœur : le domaine et les cas d'usage rendent une raison et ses paramètres");
   }

   /** Counter-example: a core class that writes its own message. */
   static final class PicksAMessage {
      String refusal(int pendingCount) {
         return MessageFormat.format(ResourceBundle.getBundle("i18n.messages").getString("ApprovalRefused"),
               pendingCount);
      }
   }
}
