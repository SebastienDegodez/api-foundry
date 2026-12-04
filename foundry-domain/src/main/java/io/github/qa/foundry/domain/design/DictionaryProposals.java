package io.github.qa.foundry.domain.design;

import java.util.Comparator;
import java.util.List;
import java.util.Optional;

/**
 * The values a team space's traffic proposes to its dictionaries (E4.7): each
 * proposable value its targets accept, observed in at least {@value #THRESHOLD}
 * exchanges, with the dictionary it is proposed to; the most observed first,
 * then by field and value.
 */
public final class DictionaryProposals {
   public static final int THRESHOLD = 2;
   static final int SHOWN = 50;
   private static final Comparator<DictionaryProposal> ORDER = Comparator
         .comparingInt((DictionaryProposal proposal) -> -proposal.observations())
         .thenComparing(proposal -> proposal.value().field()).thenComparing(proposal -> proposal.value().value());

   private final List<DictionaryProposal> proposals;

   private DictionaryProposals(List<DictionaryProposal> proposals) {
      this.proposals = List.copyOf(proposals);
   }

   /** The proposals of the values these exchanges carry. */
   public static DictionaryProposals of(List<ExchangeBodies> exchanges, ProposalTargets targets) {
      ObservedValueTally tally = new ObservedValueTally();
      exchanges.stream().flatMap(ExchangeBodies::values).filter(TrafficValue::isProposable)
            .forEach(value -> targets.dictionaryFor(value).ifPresent(dictionary -> tally.observe(dictionary, value)));
      return new DictionaryProposals(tally.counts().filter(count -> count.observations() >= THRESHOLD)
            .flatMap(count -> targets.dictionaryFor(count.value())
                  .map(dictionary -> new DictionaryProposal(count, dictionary.file())).stream())
            .sorted(ORDER).toList());
   }

   /** The first {@value #SHOWN} proposals. */
   public List<DictionaryProposal> shown() {
      return proposals.stream().limit(SHOWN).toList();
   }

   /** The proposal of this value; none when it is not proposed. */
   public Optional<DictionaryProposal> proposal(TrafficValue value) {
      return proposals.stream().filter(proposal -> proposal.value().equals(value)).findFirst();
   }
}
