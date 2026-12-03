package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Stream;

/**
 * The security rules, one per category of the OWASP API Security Top 10 (2023)
 * they are inspired by (E1.18): deterministic, versioned, pure like every audit
 * rule. Each finding names its category first ({@code API2:2023}), then what
 * the rule saw. A team turns them on with the set {@code security} of its
 * {@code .foundry/rules/audit.yaml}.
 */
public enum SecurityRule implements AuditRule {
   /** API1: a path parameter that is an integer identifier, easy to guess. */
   OBJECT_IDENTIFIERS(OwaspCategory.API1, RuleLevel.WARNING) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         return each(operations(contract, OperationTrait.NUMERIC_IDENTIFIER));
      }
   },
   /**
    * API2: an operation no security requirement applies to, unless it declares
    * itself public with its own {@code security: []}.
    */
   AUTHENTICATION(OwaspCategory.API2, RuleLevel.ERROR) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         return each(contract.operations().values().stream()
               .filter(operation -> operation.has(OperationTrait.UNSECURED))
               .filter(operation -> !operation.has(OperationTrait.PUBLIC)).map(OperationOutline::location).toList());
      }
   },
   /** API3: a schema that accepts any extra property. */
   OPEN_SCHEMAS(OwaspCategory.API3, RuleLevel.WARNING) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         return each(contract.marked(MarkKind.OPEN_SCHEMA));
      }
   },
   /** API4: strings and arrays a request takes without bound, as one finding. */
   UNBOUNDED_INPUTS(OwaspCategory.API4, RuleLevel.WARNING) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         return all(contract.marked(MarkKind.UNBOUNDED_SCHEMA));
      }
   },
   /** API5: a secured operation that declares no {@code 403} response. */
   FORBIDDEN_RESPONSES(OwaspCategory.API5, RuleLevel.WARNING) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         return each(contract.operations().values().stream()
               .filter(operation -> !operation.has(OperationTrait.UNSECURED))
               .filter(operation -> !operation.responses().declare("403")).map(OperationOutline::location).toList());
      }
   },
   /**
    * API6: an operation that changes state and declares no {@code 429} response,
    * so nothing says how its flow is throttled.
    */
   RATE_LIMITS(OwaspCategory.API6, RuleLevel.WARNING) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         return each(contract.operations().values().stream()
               .filter(operation -> operation.has(OperationTrait.CHANGES_STATE))
               .filter(operation -> !operation.responses().declare("429")).map(OperationOutline::location).toList());
      }
   },
   /**
    * API7: a name a request takes whose value is a URL the server may fetch, at
    * its first use as an input.
    */
   URL_INPUTS(OwaspCategory.API7, RuleLevel.WARNING) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         Set<Location> inputs = Set.copyOf(contract.marked(MarkKind.INPUT_NAME));
         return new PropertyNames(
               contract.names().values().stream().filter(name -> inputs.contains(name.location())).toList()).firstUses()
               .stream().filter(SecurityRule::takesUrl)
               .map(name -> observation(Stream.of(name.spelling()), List.of(name.location()))).toList();
      }
   },
   /** API8: a server reached over plain {@code http://}. */
   TRANSPORT(OwaspCategory.API8, RuleLevel.ERROR) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         return each(contract.marked(MarkKind.PLAIN_HTTP_SERVER));
      }
   },
   /** API9: a server that does not say which environment it is. */
   SERVER_INVENTORY(OwaspCategory.API9, RuleLevel.WARNING) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         return each(contract.marked(MarkKind.UNDESCRIBED_SERVER));
      }
   },
   /** API10: a {@code $ref} to a document fetched over plain {@code http://}. */
   REMOTE_REFERENCES(OwaspCategory.API10, RuleLevel.WARNING) {
      @Override
      public List<Observation> observe(ContractOutline contract) {
         return contract.references().written().stream()
               .filter(reference -> reference.target().toLowerCase(Locale.ROOT).startsWith(PLAIN_HTTP))
               .map(reference -> observation(Stream.of(reference.target()), List.of(reference.location()))).toList();
      }
   };

   private static final String PLAIN_HTTP = "http://";
   private static final Set<String> URL_WORDS = Set.of("url", "uri", "callback", "webhook", "redirect");

   private final OwaspCategory category;
   private final RuleLevel level;

   SecurityRule(OwaspCategory category, RuleLevel level) {
      this.category = category;
      this.level = level;
   }

   /** {@code security.authentication v1}, in the family security. */
   @Override
   public RuleDescriptor descriptor() {
      return new RuleDescriptor(new RuleIdentity("security." + name().toLowerCase(Locale.ROOT).replace('_', '-'), 1),
            RuleFamily.SECURITY);
   }

   @Override
   public RuleLevel level() {
      return level;
   }

   @Override
   public Optional<OwaspCategory> category() {
      return Optional.of(category);
   }

   /** One finding per place. */
   List<Observation> each(List<Location> places) {
      return places.stream().map(place -> observation(Stream.empty(), List.of(place))).toList();
   }

   /** One finding for all the places, none when there is none. */
   List<Observation> all(List<Location> places) {
      return places.stream().findFirst().map(first -> List.of(observation(Stream.empty(), places))).orElseGet(List::of);
   }

   Observation observation(Stream<String> named, List<Location> places) {
      return new Observation(new FindingArguments(Stream.concat(Stream.of(category.identifier()), named).toList()),
            new Locations(places));
   }

   private static List<Location> operations(ContractOutline contract, OperationTrait trait) {
      return contract.operations().values().stream().filter(operation -> operation.has(trait))
            .map(OperationOutline::location).toList();
   }

   /** {@code callbackUrl}, {@code redirect_uri}: its last word names a URL. */
   private static boolean takesUrl(PropertyName name) {
      String[] words = name.words().split(" ");
      return URL_WORDS.contains(words[words.length - 1]);
   }
}
