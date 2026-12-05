package io.github.qa.foundry.infrastructure.persistence.proposal;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.proposal.CoverageGap;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ItemTrace;
import io.github.qa.foundry.domain.proposal.ItemValues;
import io.github.qa.foundry.domain.proposal.Notice;
import io.github.qa.foundry.domain.proposal.Producer;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ProposalRecall;
import io.github.qa.foundry.domain.proposal.ProposalRecording;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedDelivery;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.RepresentedCalls;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.ScenarioProvenance;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.proposal.TraceSource;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * One proposal as its file holds it (EP-008-S06): what its
 * {@link ProposalRecording} told, in plain fields, and when it was first saved,
 * from which the retention counts. Never the domain objects themselves, so that
 * a domain refactoring does not change the files. Evolution rule: additions
 * only.
 */
record StoredProposal(String id, String teamSpace, String submittedAt, Delivery delivery, Text edited,
      Approved approved, List<Item> items, List<Note> notes, List<Reported> notices) {

   static StoredProposal of(Proposal proposal, Instant submittedAt) {
      Recorder recorder = new Recorder();
      proposal.recordTo(recorder);
      return recorder.stored(submittedAt);
   }

   Proposal proposal() {
      ProposalRecall recall = new ProposalRecall();
      recall.identity(new ProposalId(id), new TeamSpaceId(teamSpace));
      recall.delivery(delivery.delivery());
      Optional.ofNullable(edited).map(Text::text).ifPresent(recall::edited);
      Optional.ofNullable(approved).map(Approved::delivered).ifPresent(recall::approved);
      items.forEach(item -> recall.item(item.key(), item.provenance().provenance(), Severity.valueOf(item.severity),
            Decision.valueOf(item.decision)));
      recall.notes(notes.stream().map(Note::note).toList());
      recall.notices(notices.stream().map(Reported::notice).toList());
      return recall.proposal();
   }

   Instant submitted() {
      return Instant.parse(submittedAt);
   }

   /** The same proposal, first saved at that time. */
   StoredProposal submittedOn(Instant time) {
      return new StoredProposal(id, teamSpace, time.toString(), delivery, edited, approved, items, notes, notices);
   }

   /** Collects what a proposal records, in the stored shape. */
   private static final class Recorder implements ProposalRecording {
      private final List<Item> items = new ArrayList<>();
      private String id;
      private String teamSpace;
      private Delivery delivery;
      private Text edited;
      private Approved approved;
      private List<Note> notes = List.of();
      private List<Reported> notices = List.of();

      @Override
      public void identity(ProposalId proposalId, TeamSpaceId teamSpaceId) {
         id = proposalId.value();
         teamSpace = teamSpaceId.value();
      }

      @Override
      public void delivery(ProposedDelivery proposed) {
         delivery = Delivery.of(proposed);
      }

      @Override
      public void edited(PullRequestText text) {
         edited = Text.of(text);
      }

      @Override
      public void approved(DeliveryContent content) {
         approved = new Approved(Content.of(content.content()), Text.of(content.description()));
      }

      @Override
      public void item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision) {
         items.add(new Item(key.operation().value(), key.itemName().value(), Origin.of(provenance), severity.name(),
               decision.name()));
      }

      @Override
      public void notes(List<ProposalNote> told) {
         notes = told.stream().map(note -> new Note(note.reason(), note.parameters())).toList();
      }

      @Override
      public void notices(List<Notice> told) {
         notices = told.stream().map(notice -> new Reported(notice.operation().value(), notice.reason())).toList();
      }

      StoredProposal stored(Instant submittedAt) {
         return new StoredProposal(id, teamSpace, submittedAt.toString(), delivery, edited, approved,
               List.copyOf(items), notes, notices);
      }
   }

   /** The submitted delivery, its files as corrected, and its contract. */
   record Delivery(Content content, Contract contract) {
      static Delivery of(ProposedDelivery proposed) {
         return new Delivery(Content.of(proposed.proposed()), proposed.contract().map(Contract::of).orElse(null));
      }

      ProposedDelivery delivery() {
         return new ProposedDelivery(content.content(), Optional.ofNullable(contract).map(Contract::contract));
      }
   }

   /** The contract a proposal is designed from. */
   record Contract(String path, String content) {
      static Contract of(SourceContract contract) {
         return new Contract(contract.path().value(), contract.content().value());
      }

      SourceContract contract() {
         return new SourceContract(path, content);
      }
   }

   /** The API, file stem, files and coverage gaps of a delivery. */
   record Content(String api, String version, String fileStem, List<File> files, List<Gap> gaps) {
      static Content of(ProposedContent content) {
         ProposalSubject subject = content.subject();
         return new Content(subject.api().name().value(), subject.api().version().value(), subject.fileStem().value(),
               content.files().stream().map(File::of).toList(), content.report().gaps().stream().map(Gap::of).toList());
      }

      ProposedContent content() {
         return new ProposedContent(new ProposalSubject(ApiIdentity.of(api, version), new FileStem(fileStem)),
               new ProposedFiles(files.stream().map(File::file).toList()),
               new CoverageReport(gaps.stream().map(Gap::gap).toList()));
      }
   }

   /** One delivered file. */
   record File(String path, String content) {
      static File of(ProposedFile file) {
         return new File(file.path(), file.content());
      }

      ProposedFile file() {
         return new ProposedFile(path, content);
      }
   }

   /** What the submission could not cover. */
   record Gap(String operation, String field, Origin provenance, String reason) {
      static Gap of(CoverageGap gap) {
         return new Gap(gap.location().operation().value(), gap.location().field(), Origin.of(gap.cause().provenance()),
               gap.cause().reason());
      }

      CoverageGap gap() {
         return new CoverageGap(new OperationKey(operation), field, provenance.provenance(), reason);
      }
   }

   /** A pull request text. */
   record Text(String title, String body) {
      static Text of(PullRequestText text) {
         return new Text(text.title().value(), text.body().value());
      }

      PullRequestText text() {
         return new PullRequestText(title, body);
      }
   }

   /** The snapshot frozen at approval. */
   record Approved(Content content, Text description) {
      DeliveryContent delivered() {
         return new DeliveryContent(content.content(), description.text());
      }
   }

   /** One review item and its decision. */
   record Item(String operation, String name, Origin provenance, String severity, String decision) {
      ReviewItemKey key() {
         return new ReviewItemKey(new OperationKey(operation), new ItemName(name));
      }
   }

   /** Where an item comes from: its producer, traced values and source. */
   record Origin(String technique, Algorithm algorithm, List<Value> values, List<ValueNote> notes, Scenario scenario,
         Integer calls) {
      static Origin of(Provenance provenance) {
         Producer producer = provenance.producer();
         ItemTrace trace = provenance.trace();
         return new Origin(producer.technique(), producer.algorithm().map(Algorithm::of).orElse(null),
               trace.traced().values().stream().map(Value::of).toList(),
               trace.traced().notes().stream().map(ValueNote::of).toList(),
               trace.source().scenario().map(Scenario::of).orElse(null),
               trace.source().calls().map(RepresentedCalls::count).orElse(null));
      }

      Provenance provenance() {
         return new Provenance(new Producer(technique, Optional.ofNullable(algorithm).map(Algorithm::reference)),
               new ItemTrace(
                     new ItemValues(values.stream().map(Value::provenance).toList(),
                           notes.stream().map(ValueNote::note).toList()),
                     new TraceSource(Optional.ofNullable(scenario).map(Scenario::scenario),
                           Optional.ofNullable(calls).map(RepresentedCalls::new))));
      }
   }

   /** The versioned algorithm that produced an item. */
   record Algorithm(String id, int version) {
      static Algorithm of(AlgorithmRef algorithm) {
         return new Algorithm(algorithm.id(), algorithm.version());
      }

      AlgorithmRef reference() {
         return new AlgorithmRef(id, version);
      }
   }

   /** A traced value and its origin. */
   record Value(String path, String value, String origin) {
      static Value of(ValueProvenance value) {
         return new Value(value.path(), value.sourced().value(), value.sourced().origin());
      }

      ValueProvenance provenance() {
         return new ValueProvenance(path, value, origin);
      }
   }

   /** A note on a traced value. */
   record ValueNote(String path, String reason) {
      static ValueNote of(ItemNote note) {
         return new ValueNote(note.path(), note.reason());
      }

      ItemNote note() {
         return new ItemNote(path, reason);
      }
   }

   /** The scenario an item was produced from. */
   record Scenario(String reference, String link) {
      static Scenario of(ScenarioProvenance scenario) {
         return new Scenario(scenario.reference(), scenario.link());
      }

      ScenarioProvenance scenario() {
         return new ScenarioProvenance(reference, link);
      }
   }

   /** A note of the producer on the proposal as a whole. */
   record Note(String reason, List<String> parameters) {
      ProposalNote note() {
         return new ProposalNote(reason, parameters);
      }
   }

   /** A notice of the producer on one operation. */
   record Reported(String operation, String reason) {
      Notice notice() {
         return new Notice(new OperationKey(operation), reason);
      }
   }
}
