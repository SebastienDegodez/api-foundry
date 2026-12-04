package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.query.DictionaryProposalList.ProposedValue;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDiscardedValues;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDiscardedValuesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionaries;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.DictionaryProposal;
import io.github.qa.foundry.domain.design.DictionaryProposals;
import io.github.qa.foundry.domain.design.ExchangeBodies;
import io.github.qa.foundry.domain.design.ObservedValueNotFound;
import io.github.qa.foundry.domain.design.ProposalTargets;
import io.github.qa.foundry.domain.design.TrafficValue;
import io.github.qa.foundry.domain.design.ValueDictionary;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * Handles {@link ListDictionaryProposals} (E4.7): the values of the exchanges
 * the team space keeps ({@code ListObservedExchanges}, Traffic observation)
 * proposed to its dictionaries ({@code RetrieveTeamDictionaries}), but those
 * discarded for good ({@code RetrieveDiscardedValues}, Team context), by
 * {@link DictionaryProposals}. Only the caller's team space is read (§11
 * Isolation); nothing is stored: the proposals are computed again on each call.
 * Refused with {@code DictionaryNotReadable} when a dictionary cannot be read.
 */
public final class ListDictionaryProposalsHandler {
   private final ListObservedExchangesHandler exchanges;
   private final TeamValues team;

   public ListDictionaryProposalsHandler(ListObservedExchangesHandler exchanges,
         RetrieveTeamDictionariesHandler dictionaries, RetrieveDiscardedValuesHandler discarded) {
      this.exchanges = exchanges;
      this.team = new TeamValues(dictionaries, discarded);
   }

   public DictionaryProposalList handle(ListDictionaryProposals query) {
      return new DictionaryProposalList(
            proposals(query.teamSpaceId()).shown().stream().map(ListDictionaryProposalsHandler::view).toList(),
            DictionaryProposals.THRESHOLD);
   }

   /**
    * The proposal of this value of this field; refused with
    * {@link ObservedValueNotFound} when the team space does not propose it, a
    * value out of bounds or of another team space included.
    */
   public ProposedValue proposed(TeamSpaceId teamSpaceId, String field, String value) {
      return TrafficValue.named(field, value).flatMap(named -> proposals(teamSpaceId).proposal(named))
            .map(ListDictionaryProposalsHandler::view).orElseThrow(() -> new ObservedValueNotFound(field, value));
   }

   private DictionaryProposals proposals(TeamSpaceId teamSpaceId) {
      List<ExchangeBodies> bodies = exchanges.handle(new ListObservedExchanges(teamSpaceId)).stream()
            .map(exchange -> new ExchangeBodies(exchange.requestBody(), exchange.responseBody())).toList();
      return DictionaryProposals.of(bodies, team.targets(teamSpaceId));
   }

   private static ProposedValue view(DictionaryProposal proposal) {
      return new ProposedValue(proposal.value().field(), proposal.value().value(), proposal.observations(),
            proposal.dictionary());
   }

   /** Where Team context tells the team's dictionaries and its discards. */
   private record TeamValues(RetrieveTeamDictionariesHandler dictionaries, RetrieveDiscardedValuesHandler discarded) {
      ProposalTargets targets(TeamSpaceId teamSpaceId) {
         List<ValueDictionary> read = dictionaries.handle(new RetrieveTeamDictionaries(teamSpaceId)).stream()
               .map(dictionary -> new ValueDictionary(dictionary.name(), dictionary.field(), dictionary.values()))
               .toList();
         Set<TrafficValue> thrown = discarded.handle(new RetrieveDiscardedValues(teamSpaceId)).stream()
               .flatMap(value -> TrafficValue.named(value.field(), value.value()).stream()).collect(Collectors.toSet());
         return new ProposalTargets(read, thrown);
      }
   }
}
