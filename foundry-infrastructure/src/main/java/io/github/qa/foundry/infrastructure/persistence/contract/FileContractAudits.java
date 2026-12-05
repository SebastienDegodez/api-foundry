package io.github.qa.foundry.infrastructure.persistence.contract;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.contract.port.AuditsKept;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.domain.contract.AuditReport;
import io.github.qa.foundry.domain.contract.AuditedContract;
import io.github.qa.foundry.domain.contract.AuditedRuleset;
import io.github.qa.foundry.domain.contract.ContractAudit;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.ContractOrigin;
import io.github.qa.foundry.domain.contract.DisabledRules;
import io.github.qa.foundry.domain.contract.Finding;
import io.github.qa.foundry.domain.contract.FindingArguments;
import io.github.qa.foundry.domain.contract.Findings;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.Locations;
import io.github.qa.foundry.domain.contract.Observation;
import io.github.qa.foundry.domain.contract.RuleCitation;
import io.github.qa.foundry.domain.contract.RuleDescriptor;
import io.github.qa.foundry.domain.contract.RuleFamily;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.contract.RuleLevel;
import io.github.qa.foundry.domain.contract.Site;
import io.github.qa.foundry.domain.contract.SiteKind;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiName;
import io.github.qa.foundry.domain.shared.ApiVersion;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.ByteBuffer;
import java.nio.channels.FileChannel;
import java.nio.channels.FileLock;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Instant;
import java.util.List;
import java.util.Optional;

/**
 * The last audit of each contract, per team space, and the repository its git
 * contracts were read from, kept on disk so that they survive a restart and
 * every replica sharing the directory sees the same ones (E1.9, PRD §11
 * Scalability): one JSON document per team space in
 * {@code <directory>/<team space>/audits.json}. Each change reads and rewrites
 * the document under an exclusive file lock, each read holds a shared one, so
 * two replicas never lose each other's audits. A document it cannot read (torn,
 * or written by a later version) counts as no audit, with a warning: the next
 * audit writes it again. A team space reads only its own document (§11
 * Isolation).
 */
public final class FileContractAudits implements ContractAudits {
   private static final System.Logger LOG = System.getLogger(FileContractAudits.class.getName());
   private static final String FILE = "audits.json";
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);
   private final Path directory;

   public FileContractAudits(Path directory) {
      this.directory = directory;
   }

   @Override
   public synchronized void replace(TeamSpaceId teamSpaceId, SourceKind source, Optional<RepositoryName> readFrom,
         List<ContractAudited> audited) {
      Path file = file(teamSpaceId);
      try {
         Files.createDirectories(file.getParent());
         try (FileChannel channel = FileChannel.open(file, StandardOpenOption.CREATE, StandardOpenOption.READ,
               StandardOpenOption.WRITE); FileLock lock = channel.lock()) {
            KeptAudits audits = new KeptAudits(read(file, channel));
            audits.replace(source, readFrom, audited);
            byte[] document = JSON.writeValueAsBytes(Document.of(audits.kept()));
            channel.truncate(0);
            channel.write(ByteBuffer.wrap(document), 0);
            channel.force(true);
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot write the audits " + file, e);
      }
   }

   @Override
   public synchronized AuditsKept kept(TeamSpaceId teamSpaceId) {
      Path file = file(teamSpaceId);
      if (!Files.exists(file)) {
         return Document.EMPTY.kept();
      }
      try (FileChannel channel = FileChannel.open(file, StandardOpenOption.READ);
            FileLock lock = channel.lock(0, Long.MAX_VALUE, true)) {
         return read(file, channel);
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the audits " + file, e);
      }
   }

   private Path file(TeamSpaceId teamSpaceId) {
      return directory.resolve(teamSpaceId.value()).resolve(FILE);
   }

   private static AuditsKept read(Path file, FileChannel channel) throws IOException {
      ByteBuffer content = ByteBuffer.allocate(Math.toIntExact(channel.size()));
      while (content.hasRemaining() && channel.read(content, content.position()) >= 0) {
         // reads the whole document under the lock
      }
      if (content.position() == 0) {
         return Document.EMPTY.kept();
      }
      try {
         return JSON
               .readValue(new String(content.array(), 0, content.position(), StandardCharsets.UTF_8), Document.class)
               .kept();
      } catch (JsonProcessingException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Ignored the unreadable audits {0}: {1}", file, unreadable.getMessage());
         return Document.EMPTY.kept();
      }
   }

   /** The audits of one team space as a file. Additions only. */
   record Document(Repository repository, List<Audit> audits) {
      static final Document EMPTY = new Document(null, List.of());

      static Document of(AuditsKept kept) {
         return new Document(kept.readFrom().map(Repository::of).orElse(null),
               kept.audits().stream().map(Audit::of).toList());
      }

      AuditsKept kept() {
         return new AuditsKept(audits.stream().map(Audit::audited).toList(),
               Optional.ofNullable(repository).map(Repository::repositoryName));
      }
   }

   /** The repository git audits were read from. */
   record Repository(String forge, String name) {
      static Repository of(RepositoryName repository) {
         return new Repository(repository.forge().name(), repository.value());
      }

      RepositoryName repositoryName() {
         return new RepositoryName(Forge.valueOf(forge), name);
      }
   }

   /** One audited contract, its ruleset and its findings. */
   record Audit(String api, String version, String source, String artifact, Rule ruleset, List<Rule> disabled,
         List<Found> findings, String auditedAt) {
      static Audit of(ContractAudited audited) {
         AuditedContract contract = audited.audit().contract();
         AuditReport report = audited.audit().report();
         return new Audit(contract.api().name().value(), contract.api().version().value(),
               contract.origin().source().name(), contract.origin().artifact(), Rule.of(report.ruleset().identity()),
               report.ruleset().disabled().values().stream().map(Rule::of).toList(),
               report.findings().values().stream().map(Found::of).toList(), audited.auditedAt().toString());
      }

      ContractAudited audited() {
         return new ContractAudited(new ContractAudit(
               new AuditedContract(new ApiIdentity(new ApiName(api), new ApiVersion(version)),
                     new ContractOrigin(SourceKind.valueOf(source), artifact)),
               new AuditReport(
                     new AuditedRuleset(ruleset.identity(),
                           new DisabledRules(disabled.stream().map(Rule::identity).toList())),
                     new Findings(findings.stream().map(Found::finding).toList()))),
               Instant.parse(auditedAt));
      }
   }

   /** A versioned rule or ruleset. */
   record Rule(String id, int version) {
      static Rule of(RuleIdentity identity) {
         return new Rule(identity.id(), identity.version());
      }

      RuleIdentity identity() {
         return new RuleIdentity(id, version);
      }
   }

   /** One finding: the rule it cites and what that rule saw. */
   record Found(Rule rule, String family, String level, List<String> arguments, List<Place> places) {
      static Found of(Finding finding) {
         RuleCitation citation = finding.citation();
         return new Found(Rule.of(citation.rule().identity()), citation.rule().family().name(), citation.level().name(),
               finding.observation().arguments().values(),
               finding.observation().locations().values().stream().map(Place::of).toList());
      }

      Finding finding() {
         return new Finding(
               new RuleCitation(new RuleDescriptor(rule.identity(), RuleFamily.valueOf(family)),
                     RuleLevel.valueOf(level)),
               new Observation(new FindingArguments(arguments),
                     new Locations(places.stream().map(Place::location).toList())));
      }
   }

   /** Where a finding is written in its contract. */
   record Place(String site, String kind, int line) {
      static Place of(Location location) {
         return new Place(location.site().name(), location.site().kind().name(), location.line().number());
      }

      Location location() {
         return Location.of(new Site(site, SiteKind.valueOf(kind)), line);
      }
   }
}
