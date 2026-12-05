package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Stream;

/**
 * Deduces the links the {@code Location} header of the traffic shows (E3.4),
 * pure and deterministic. Each observed call (at most {@value #MOST_CALLS})
 * belongs to the operation of the contract its method and path match; the path
 * of its {@code Location} (a path, or that of an absolute URL, without query
 * nor fragment, at most {@value #LONGEST_LOCATION} characters) matched against
 * the contract's {@code GET} operations names the operation it leads to,
 * another than the one called. Each path parameter of that target is fed by the
 * top-level member of the call's response body (at most {@value #LONGEST_BODY}
 * characters read) that holds the identifier the {@code Location} names at its
 * place ({@code $response.body#/id}): a runtime expression cannot cut a header,
 * so the identifier is taken where the body gives it. One link per operation
 * and target, each parameter's expression the one most calls agree on, the
 * first observed on a tie, counted by the calls whose {@code Location} named
 * that target and whose body fed at least one of its parameters. A member whose
 * name is not plain or reads as a value feeds nothing: only names leave the
 * deduction, never an observed value (§11 Données).
 */
public final class LocationLinks {
   public static final int MOST_CALLS = 1000;
   static final int LONGEST_LOCATION = 2048;
   static final int LONGEST_BODY = 64 * 1024;
   private static final Pattern RELATIVE = Pattern.compile("(/(?:[^/?#][^?#]*+)?)(?:[?#].*)?");
   private static final Pattern ABSOLUTE = Pattern.compile(
         "(?:[A-Za-z][A-Za-z0-9+.\\-]*:)?//(?:\\[[0-9A-Fa-f:.]++\\]|[^/?#\\[\\]]*+)(?::[0-9]*+)?(/[^?#]*)?(?:[?#].*)?");
   private static final Pattern MEMBER = Pattern.compile("[A-Za-z0-9_\\-]{1,64}");
   private static final Pattern WHOLE_NUMBER = Pattern.compile("-?[0-9]{1,18}");
   private static final String READ = "GET";
   private static final String ROOT = "/";
   private static final String BODY = "$response.body#/";
   private static final PathDecisions NO_DECISION = new PathDecisions(List.of());

   public DeducedLinks deduce(WorkflowOperations operations, List<LocationCall> calls) {
      OperationTemplates templates = new OperationTemplates(
            operations.operations().stream().map(WorkflowOperation::key).toList());
      Map<StepChain, LinkTally> tallies = new LinkedHashMap<>();
      calls.stream().limit(MOST_CALLS).flatMap(call -> sighting(templates, call).stream())
            .filter(seen -> !seen.parameters().isEmpty())
            .forEach(seen -> tallies.computeIfAbsent(seen.chain(), chain -> new LinkTally()).count(seen.parameters()));
      return new DeducedLinks(
            tallies.entrySet().stream().map(entry -> deduced(operations, entry.getKey(), entry.getValue())).toList());
   }

   /**
    * The path a {@code Location} names: itself when it is a path, the path of an
    * absolute URL or of a network-path reference ({@code //host/orders/A}), its
    * host a name or a bracketed IPv6 address ({@code [::1]}), {@code /} when it
    * has none; without query nor fragment.
    */
   static Optional<String> path(String location) {
      String written = location.strip();
      if (written.length() > LONGEST_LOCATION) {
         return Optional.empty();
      }
      return Stream.of(RELATIVE.matcher(written), ABSOLUTE.matcher(written)).filter(Matcher::matches).findFirst()
            .map(matched -> Optional.ofNullable(matched.group(1)).orElse(ROOT));
   }

   /**
    * The call's operation and the {@code GET} operation its {@code Location}
    * names, matched as a {@code GET} of that path.
    */
   private static Optional<Sighting> sighting(OperationTemplates templates, LocationCall call) {
      return templates.match(call.call(), NO_DECISION)
            .flatMap(producer -> path(call.answer().location())
                  .flatMap(path -> templates.match(new CallTarget(READ, path), NO_DECISION))
                  .filter(target -> !target.operation().equals(producer.operation()))
                  .map(target -> new Sighting(new StepChain(producer.operation(), target.operation()),
                        expressions(target.values(), call.answer().body()))));
   }

   /**
    * For each path parameter of the target, the member of the body that holds the
    * value the {@code Location} gives it.
    */
   private static SequencedMap<String, String> expressions(PathValues values, String body) {
      JsonMembers members = members(body);
      SequencedMap<String, String> expressions = new LinkedHashMap<>();
      values.names().forEach(name -> values.value(name).flatMap(value -> member(members, value))
            .ifPresent(member -> expressions.put(name, BODY + member)));
      return expressions;
   }

   private static JsonMembers members(String body) {
      if (body.length() > LONGEST_BODY) {
         return JsonMembers.of("");
      }
      try {
         return JsonMembers.of(body);
      } catch (IndexOutOfBoundsException malformed) {
         return JsonMembers.of("");
      }
   }

   /** The first plain member whose value is that identifier. */
   private static Optional<String> member(JsonMembers members, String identifier) {
      return members.names().stream().map(quoted -> quoted.substring(1, quoted.length() - 1))
            .filter(name -> MEMBER.matcher(name).matches() && SafeName.writable(name))
            .filter(name -> members.member(name).filter(value -> holds(value, identifier)).isPresent()).findFirst();
   }

   /** Whether a member's JSON value is that identifier, as text or as a number. */
   private static boolean holds(String value, String identifier) {
      return value.equals(JsonMembers.quoted(identifier))
            || WHOLE_NUMBER.matcher(identifier).matches() && value.equals(identifier);
   }

   private static DeducedLink deduced(WorkflowOperations operations, StepChain chain, LinkTally tally) {
      Optional<String> identifier = operations.find(chain.consumer()).flatMap(WorkflowOperation::identifier)
            .filter(StepGrounding::plain);
      return new DeducedLink(new ProducerLink(chain.producer(),
            new TracedLink(new ContractLink(new LinkTarget(identifier, Optional.of(chain.consumer())), tally.chosen()),
                  LinkSource.LOCATION)),
            tally.calls());
   }

   /**
    * One call whose {@code Location} named a target: the operations, and the
    * expression found for each parameter.
    */
   private record Sighting(StepChain chain, SequencedMap<String, String> parameters) {
   }

   /** The calls of one operation whose {@code Location} named one target. */
   private static final class LinkTally {
      private final List<SequencedMap<String, String>> sightings = new ArrayList<>();

      void count(SequencedMap<String, String> parameters) {
         sightings.add(parameters);
      }

      int calls() {
         return sightings.size();
      }

      /** Each parameter's expression most calls agree on, the first on a tie. */
      List<LinkParameter> chosen() {
         Map<String, Map<String, Integer>> votes = new LinkedHashMap<>();
         sightings.forEach(seen -> seen.forEach((name, expression) -> votes
               .computeIfAbsent(name, empty -> new LinkedHashMap<>()).merge(expression, 1, Integer::sum)));
         return votes.entrySet().stream().map(vote -> new LinkParameter(vote.getKey(), mostSeen(vote.getValue())))
               .toList();
      }

      private static String mostSeen(Map<String, Integer> expressions) {
         return expressions.entrySet().stream().reduce((best, next) -> next.getValue() > best.getValue() ? next : best)
               .orElseThrow().getKey();
      }
   }
}
