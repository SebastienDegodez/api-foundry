package io.github.qa.foundry.architecture;

import com.tngtech.archunit.core.domain.JavaClass;
import com.tngtech.archunit.core.domain.JavaClasses;
import com.tngtech.archunit.core.domain.JavaField;
import com.tngtech.archunit.core.domain.JavaMember;
import com.tngtech.archunit.core.domain.JavaModifier;
import com.tngtech.archunit.lang.ArchCondition;
import com.tngtech.archunit.lang.ConditionEvents;
import com.tngtech.archunit.lang.SimpleConditionEvent;
import com.tngtech.archunit.core.importer.ClassFileImporter;
import com.tngtech.archunit.core.importer.ImportOption;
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
import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.stream.Stream;

import static com.tngtech.archunit.lang.syntax.ArchRuleDefinition.classes;
import static com.tngtech.archunit.lang.syntax.ArchRuleDefinition.noClasses;
import static com.tngtech.archunit.lang.syntax.ArchRuleDefinition.noFields;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.junit.jupiter.api.Assertions.assertThrows;

class ArchitectureTest {
   private static final ArchRule SERVICE_LOADER_ONLY_IN_PLUGIN = noClasses().that()
         .resideOutsideOfPackage("io.github.qa.foundry.infrastructure.plugin..").should().dependOnClassesThat()
         .belongToAnyOf(ServiceLoader.class)
         .as("ServiceLoader réservé à infrastructure.plugin : la découverte des algorithmes est un détail technique");

   /**
    * Abbreviations a domain name never uses (Object Calisthenics rule 6): each is
    * matched against the words of a field, record component or method name.
    */
   private static final Set<String> ABBREVIATIONS = Set.of("arr", "attr", "calc", "cfg", "cnt", "conf", "ctx", "curr",
         "desc", "dst", "err", "idx", "impl", "len", "mgr", "msg", "num", "obj", "param", "params", "pr", "prev", "ref",
         "req", "resp", "spec", "src", "str", "tmp", "util", "val");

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
   void entryPointsTakeTheirDependenciesThroughTheirConstructor() {
      JavaClasses entryPoints = new ClassFileImporter().withImportOption(ImportOption.Predefined.DO_NOT_INCLUDE_TESTS)
            .importPackages("io.github.qa.foundry.app");
      ArchRule rule = noFields().should().beAnnotatedWith("jakarta.inject.Inject")
            .as("injection par constructeur seulement : un champ injecté cache une dépendance");

      rule.check(entryPoints);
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

   @Test
   void domainClassesHoldAtMostTwoInstanceFields() {
      atMostTwoInstanceFields("io.github.qa.foundry.domain..").check(modules);
   }

   @Test
   void atMostTwoInstanceFieldsFailsOnAClassWithThreeFields() {
      JavaClasses counterExample = new ClassFileImporter().importClasses(ThreeComponents.class);

      AssertionError failure = assertThrows(AssertionError.class,
            () -> atMostTwoInstanceFields("io.github.qa.foundry.architecture..").check(counterExample));

      assertTrue(failure.getMessage().contains(ThreeComponents.class.getSimpleName()), failure.getMessage());
   }

   @Test
   void domainNamesUseNoAbbreviation() {
      noAbbreviatedNames("io.github.qa.foundry.domain..").check(modules);
   }

   @Test
   void noAbbreviatedNamesFailsOnAnAbbreviatedComponent() {
      JavaClasses counterExample = new ClassFileImporter().importClasses(AbbreviatedComponent.class);

      AssertionError failure = assertThrows(AssertionError.class,
            () -> noAbbreviatedNames("io.github.qa.foundry.architecture..").check(counterExample));

      assertTrue(failure.getMessage().contains(AbbreviatedComponent.class.getSimpleName()), failure.getMessage());
   }

   /**
    * Object Calisthenics rule 8 on the domain: no class, record or enum holds more
    * than two instance fields; a third becomes a value object named in domain
    * language.
    */
   private static ArchRule atMostTwoInstanceFields(String domainPackage) {
      return classes().that().resideInAPackage(domainPackage)
            .should(new ArchCondition<JavaClass>("hold at most two instance fields") {
               @Override
               public void check(JavaClass javaClass, ConditionEvents events) {
                  List<String> fields = javaClass.getFields().stream().filter(ArchitectureTest::isInstanceField)
                        .map(JavaField::getName).toList();
                  events.add(new SimpleConditionEvent(javaClass, fields.size() <= 2,
                        javaClass.getName() + " holds " + fields.size() + " instance fields " + fields));
               }
            }).as("Object Calisthenics règle 8 : au plus deux attributs d'instance par classe du domaine");
   }

   /**
    * Object Calisthenics rule 6 on the domain: no field, record component or
    * method name holds a word of {@link #ABBREVIATIONS}.
    */
   private static ArchRule noAbbreviatedNames(String domainPackage) {
      return classes().that().resideInAPackage(domainPackage)
            .should(new ArchCondition<JavaClass>("name no field or method with an abbreviation") {
               @Override
               public void check(JavaClass javaClass, ConditionEvents events) {
                  Stream.concat(javaClass.getFields().stream(), javaClass.getMethods().stream())
                        .filter(member -> !member.getModifiers().contains(JavaModifier.SYNTHETIC))
                        .filter(member -> !member.getName().contains("$")).filter(ArchitectureTest::isAbbreviated)
                        .forEach(member -> events.add(SimpleConditionEvent.violated(member,
                              javaClass.getName() + "." + member.getName() + " uses an abbreviation")));
               }
            }).as("Object Calisthenics règle 6 : aucune abréviation dans les noms du domaine");
   }

   private static boolean isInstanceField(JavaField field) {
      return !field.getModifiers().contains(JavaModifier.STATIC)
            && !field.getModifiers().contains(JavaModifier.SYNTHETIC);
   }

   /**
    * Whether one word of the name, split on case changes and underscores, is an
    * abbreviation.
    */
   private static boolean isAbbreviated(JavaMember member) {
      return Stream.of(member.getName().split("_|(?<=[a-z0-9])(?=[A-Z])"))
            .anyMatch(word -> ABBREVIATIONS.contains(word.toLowerCase(Locale.ROOT)));
   }

   /** Counter-example: a domain-like record with three components. */
   record ThreeComponents(String technique, String algorithm, String scenario) {
   }

   /** Counter-example: a domain-like record whose component is abbreviated. */
   record AbbreviatedComponent(String prLanguage) {
   }
}
