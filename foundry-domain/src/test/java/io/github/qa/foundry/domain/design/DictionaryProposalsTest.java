package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The values of the traffic proposed to the team's dictionaries (E4.7): counted
 * by exchange, observed at least twice, to the first dictionary that targets
 * their field and lacks them, never discarded; the most observed first.
 */
class DictionaryProposalsTest {
   private static final ValueDictionary STATUSES = new ValueDictionary("order-status.csv", "status",
         List.of("PENDING", "PAID"));
   private static final ProposalTargets TARGETS = new ProposalTargets(List.of(STATUSES), Set.of());

   @Test
   void proposesAValueObservedInSeveralExchangesWithItsCount() {
      DictionaryProposals proposals = DictionaryProposals.of(orders("SHIPPED", 12), TARGETS);

      DictionaryProposal shipped = proposal("order.status", "SHIPPED", 12, "order-status.csv");
      assertEquals(List.of(shipped), proposals.shown());
      assertEquals(Optional.of(shipped), proposals.proposal(new TrafficValue("order.status", "SHIPPED")));
      assertEquals(Optional.empty(), proposals.proposal(new TrafficValue("order.status", "PAID")));
   }

   @Test
   void countsAnExchangeOnceWhateverTimesItCarriesTheValue() {
      ExchangeBodies twice = new ExchangeBodies(Optional.of("{\"order\":{\"status\":\"SHIPPED\"}}"),
            Optional.of("[{\"order\":{\"status\":\"SHIPPED\"}},{\"order\":{\"status\":\"SHIPPED\"}}]"));

      assertEquals(List.of(), DictionaryProposals.of(List.of(twice), TARGETS).shown());
      assertEquals(List.of(proposal("order.status", "SHIPPED", 2, "order-status.csv")),
            DictionaryProposals.of(List.of(twice, twice), TARGETS).shown());
   }

   @Test
   void proposesNeitherAValueHeldSeenOnceDiscardedNorOfAnUntargetedField() {
      List<ExchangeBodies> exchanges = new ArrayList<>(orders("PAID", 5));
      exchanges.addAll(orders("RETURNED", 1));
      exchanges.addAll(orders("DELAYED", 2));
      exchanges.addAll(IntStream.range(0, 3).mapToObj(index -> response("{\"order\":{\"state\":\"LOST\"}}")).toList());

      ProposalTargets discarding = new ProposalTargets(List.of(STATUSES),
            Set.of(new TrafficValue("order.status", "DELAYED")));

      assertEquals(List.of(), DictionaryProposals.of(exchanges, discarding).shown());
   }

   @Test
   void proposesNoSecretMaskedOrSyntheticValue() {
      ValueDictionary emails = new ValueDictionary("emails.csv", "email", List.of("a@payments.fr"));
      ValueDictionary passwords = new ValueDictionary("passwords.csv", "password", List.of("changeme"));
      List<ExchangeBodies> exchanges = new ArrayList<>(orders("***", 3));
      exchanges.addAll(orders("ghp_abcdefghijklmnopqrstuvwxyz0123456789AB", 3));
      exchanges.addAll(IntStream.range(0, 3)
            .mapToObj(index -> response(
                  "{\"customer\":{\"email\":\"lea.durand@example.com\"},\"user\":{\"password\":\"Sup3r-Secret\"}}"))
            .toList());

      assertEquals(List.of(), DictionaryProposals
            .of(exchanges, new ProposalTargets(List.of(STATUSES, emails, passwords), Set.of())).shown());
   }

   // A glued credential name (userpwd, loginpwd) names a credential, and a
   // dictionary whose own field names one is never a target: a value of the
   // traffic never reaches a password dictionary, whatever its field is called
   @Test
   void proposesNoValueToADictionaryOfCredentialsNorOfAGluedCredentialField() {
      ValueDictionary passwords = new ValueDictionary("test-logins.yaml", "user.pwd", List.of("<password>"));
      ValueDictionary pins = new ValueDictionary("pins.csv", "user.pin", List.of("0000"));
      List<ExchangeBodies> exchanges = new ArrayList<>();
      IntStream.range(0, 3).forEach(index -> exchanges.add(response(
            "{\"login\":{\"userpwd\":\"hunter2\",\"loginpwd\":\"hunter3\"},\"account\":{\"userpin\":\"4321\"}}")));

      assertEquals(List.of(),
            DictionaryProposals.of(exchanges, new ProposalTargets(List.of(passwords, pins), Set.of())).shown());
   }

   @Test
   void proposesToTheFirstDictionaryTargetingTheFieldByItsNormalizedName() {
      ValueDictionary first = new ValueDictionary("a-status.csv", "Status", List.of());
      ValueDictionary second = new ValueDictionary("b-status.csv", "status", List.of());
      ValueDictionary holding = new ValueDictionary("0-status.yaml", "STATUS", List.of("SHIPPED"));

      assertEquals(List.of(proposal("order.status", "SHIPPED", 2, "a-status.csv")), DictionaryProposals
            .of(orders("SHIPPED", 2), new ProposalTargets(List.of(first, second), Set.of())).shown());
      assertEquals(List.of(), DictionaryProposals
            .of(orders("SHIPPED", 2), new ProposalTargets(List.of(holding, first), Set.of())).shown());
   }

   @Test
   void ordersTheMostObservedFirstThenByFieldAndValue() {
      List<ExchangeBodies> exchanges = new ArrayList<>(orders("DELAYED", 2));
      exchanges.addAll(orders("SHIPPED", 3));
      exchanges.addAll(orders("CANCELLED", 2));
      exchanges.addAll(IntStream.range(0, 2).mapToObj(index -> response("{\"a\":{\"status\":\"ZULU\"}}")).toList());

      assertEquals(
            List.of(proposal("order.status", "SHIPPED", 3, "order-status.csv"),
                  proposal("a.status", "ZULU", 2, "order-status.csv"),
                  proposal("order.status", "CANCELLED", 2, "order-status.csv"),
                  proposal("order.status", "DELAYED", 2, "order-status.csv")),
            DictionaryProposals.of(exchanges, TARGETS).shown());
   }

   @Test
   void showsAtMostFifty() {
      List<ExchangeBodies> exchanges = new ArrayList<>();
      IntStream.range(0, 2).forEach(
            time -> exchanges.add(response(IntStream.range(0, 60).mapToObj(index -> "{\"status\":\"S" + index + "\"}")
                  .collect(java.util.stream.Collectors.joining(",", "[", "]")))));

      DictionaryProposals proposals = DictionaryProposals.of(exchanges, TARGETS);
      assertEquals(DictionaryProposals.SHOWN, proposals.shown().size());
      assertEquals(2, proposals.proposal(new TrafficValue("status", "S59")).orElseThrow().observations());

   }

   @Test
   void aBusyFieldOfUniqueValuesNeverKeepsAnotherFieldFromBeingProposed() {
      ValueDictionary references = new ValueDictionary("references.csv", "reference", List.of("R-0"));
      List<ExchangeBodies> exchanges = new ArrayList<>(IntStream.range(0, 10_000)
            .mapToObj(index -> response("{\"order\":{\"reference\":\"R-" + (index + 1) + "\"}}")).toList());
      exchanges.addAll(orders("SHIPPED", 12));

      assertEquals(List.of(proposal("order.status", "SHIPPED", 12, "order-status.csv")),
            DictionaryProposals.of(exchanges, new ProposalTargets(List.of(STATUSES, references), Set.of())).shown());
   }

   @Test
   void fieldPathsKeyedByIdentifiersNeverKeepAValueFromBeingProposed() {
      List<ExchangeBodies> exchanges = new ArrayList<>(IntStream.range(0, 5_000)
            .mapToObj(index -> response("{\"orders\":{\"O-" + index + "\":{\"status\":\"S" + index + "\"}}}"))
            .toList());
      exchanges.addAll(orders("SHIPPED", 12));

      assertEquals(List.of(proposal("order.status", "SHIPPED", 12, "order-status.csv")),
            DictionaryProposals.of(exchanges, TARGETS).shown());
   }

   @Test
   void aFullTallyForgetsTheOldestValueSeenOnceToCountANewOne() {
      DictionaryValueTally tally = new DictionaryValueTally();
      IntStream.range(0, DictionaryValueTally.MOST).forEach(index -> tally.observe(new TrafficValue("s", "V" + index)));
      tally.observe(new TrafficValue("s", "V0"));
      tally.observe(new TrafficValue("s", "SHIPPED"));
      tally.observe(new TrafficValue("s", "SHIPPED"));

      assertEquals(DictionaryValueTally.MOST, tally.counts().count());
      assertEquals(List.of(new ObservedValueCount(new TrafficValue("s", "V0"), 2),
            new ObservedValueCount(new TrafficValue("s", "V2"), 1)), tally.counts().limit(2).toList());
      assertEquals(new ObservedValueCount(new TrafficValue("s", "SHIPPED"), 2),
            tally.counts().reduce((first, last) -> last).orElseThrow());
   }

   @Test
   void aFullTallyOfValuesSeenOftenCountsNoNewOne() {
      DictionaryValueTally tally = new DictionaryValueTally();
      IntStream.range(0, 2 * DictionaryValueTally.MOST)
            .forEach(index -> tally.observe(new TrafficValue("s", "V" + index % DictionaryValueTally.MOST)));
      tally.observe(new TrafficValue("s", "NEW"));
      tally.observe(new TrafficValue("s", "V0"));

      assertEquals(DictionaryValueTally.MOST, tally.counts().count());
      assertEquals(3, tally.counts().findFirst().orElseThrow().observations());
   }

   private static List<ExchangeBodies> orders(String status, int count) {
      return IntStream.range(0, count).mapToObj(index -> response("{\"order\":{\"status\":\"" + status + "\"}}"))
            .toList();
   }

   private static ExchangeBodies response(String body) {
      return new ExchangeBodies(Optional.empty(), Optional.of(body));
   }

   private static DictionaryProposal proposal(String field, String value, int observations, String dictionary) {
      return new DictionaryProposal(new ObservedValueCount(new TrafficValue(field, value), observations), dictionary);
   }
}
