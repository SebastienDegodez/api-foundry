package io.github.qa.foundry.infrastructure.persistence.proposal;

import com.fasterxml.jackson.annotation.JsonInclude;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.proposal.port.KeptProposals;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.ByteBuffer;
import java.nio.channels.FileChannel;
import java.nio.channels.FileLock;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.NoSuchFileException;
import java.nio.file.Path;
import java.nio.file.StandardCopyOption;
import java.nio.file.StandardOpenOption;
import java.nio.file.attribute.BasicFileAttributes;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.time.Clock;
import java.time.Instant;
import java.util.Comparator;
import java.util.HashMap;
import java.util.HexFormat;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The proposals of every team space, kept on disk so that they survive a
 * restart and every replica sharing the directory serves the same ones
 * (EP-008-S06, PRD §11 Scalability): one JSON document per proposal in
 * {@code <directory>/<team space>/proposals/<SHA-256 of its id>.json}, with the
 * time it was first saved, from which its retention counts (H3). A save writes
 * the next document beside it and moves it in place atomically, under an
 * exclusive lock of {@code <team space>/proposals.lock}: a reader sees the
 * former or the next document whole, a crash while writing keeps the former.
 * Within the replica a proposal is loaded once and served as the same object
 * while its file is unchanged, so two requests deciding at once both count;
 * once another replica saved it, it is loaded again. Two replicas saving the
 * same proposal at once keep the last save, logged; the decision journal keeps
 * both decisions. A document it cannot read is skipped with a warning. A team
 * space reads only its own proposals (P-I4, §11 Isolation).
 */
public final class FileProposalStore implements ProposalRepository, KeptProposals {
   private static final System.Logger LOG = System.getLogger(FileProposalStore.class.getName());
   private static final String PROPOSALS = "proposals";
   private static final String LOCK = "proposals.lock";
   private static final String SUFFIX = ".json";
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES)
         .setSerializationInclusion(JsonInclude.Include.NON_NULL);
   private final Path directory;
   private final Clock clock;
   private final Map<Path, Loaded> loaded = new HashMap<>();

   public FileProposalStore(Path directory, Clock clock) {
      this.directory = directory;
      this.clock = clock;
   }

   @Override
   public synchronized Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
      return load(file(teamSpaceId, id)).map(Loaded::proposal)
            .filter(proposal -> proposal.isIdentifiedBy(id, teamSpaceId));
   }

   @Override
   public synchronized void save(Proposal proposal) {
      StoredProposal stored = StoredProposal.of(proposal, Instant.EPOCH);
      TeamSpaceId teamSpaceId = new TeamSpaceId(stored.teamSpace());
      Path file = file(teamSpaceId, new ProposalId(stored.id()));
      try {
         Files.createDirectories(file.getParent());
         try (FileChannel guard = lockOf(teamSpaceId); FileLock lock = guard.lock()) {
            Optional<Version> current = Version.of(file);
            Optional<Loaded> known = Optional.ofNullable(loaded.get(file));
            known.filter(former -> current.isPresent() && !former.version().equals(current.get()))
                  .ifPresent(former -> LOG.log(System.Logger.Level.WARNING,
                        "The proposal {0} of {1} changed on another replica since it was loaded: this save replaces it",
                        stored.id(), stored.teamSpace()));
            Instant submittedAt = known.map(Loaded::submittedAt)
                  .or(() -> current.flatMap(version -> read(file)).map(StoredProposal::submitted))
                  .orElseGet(clock::instant);
            write(file, stored.submittedOn(submittedAt));
            loaded.put(file, new Loaded(proposal, submittedAt, Version.of(file).orElseThrow()));
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot save the proposal " + file, e);
      }
   }

   @Override
   public synchronized List<Proposal> allIn(TeamSpaceId teamSpaceId) {
      return files(teamSpaceId).stream().flatMap(file -> load(file).stream())
            .filter(kept -> kept.proposal().belongsTo(teamSpaceId)).sorted(Comparator.comparing(Loaded::submittedAt))
            .map(Loaded::proposal).toList();
   }

   @Override
   public synchronized List<TeamSpaceId> teamSpaces() {
      if (!Files.isDirectory(directory)) {
         return List.of();
      }
      try (Stream<Path> spaces = Files.list(directory)) {
         return spaces.filter(space -> Files.isDirectory(space.resolve(PROPOSALS))).sorted()
               .map(space -> new TeamSpaceId(space.getFileName().toString())).toList();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot list the team spaces holding proposals in " + directory, e);
      }
   }

   @Override
   public synchronized void forgetSubmittedBefore(TeamSpaceId teamSpaceId, Instant oldestKept) {
      List<Path> files = files(teamSpaceId);
      if (files.isEmpty()) {
         return;
      }
      try (FileChannel guard = lockOf(teamSpaceId); FileLock lock = guard.lock()) {
         for (Path file : files) {
            if (submittedAt(file).filter(submitted -> submitted.isBefore(oldestKept)).isPresent()) {
               Files.deleteIfExists(file);
               loaded.remove(file);
            }
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot forget the expired proposals of " + teamSpaceId.value(), e);
      }
   }

   private Optional<Loaded> load(Path file) {
      Optional<Version> current = Version.of(file);
      if (current.isEmpty()) {
         loaded.remove(file);
         return Optional.empty();
      }
      Loaded known = loaded.get(file);
      if (known != null && known.version().equals(current.get())) {
         return Optional.of(known);
      }
      Optional<Loaded> fresh = read(file).flatMap(stored -> rebuilt(file, stored))
            .map(proposal -> proposal.withVersion(current.get()));
      fresh.ifPresentOrElse(kept -> loaded.put(file, kept), () -> loaded.remove(file));
      return fresh;
   }

   private static Optional<LoadedDraft> rebuilt(Path file, StoredProposal stored) {
      try {
         return Optional.of(new LoadedDraft(stored.proposal(), stored.submitted()));
      } catch (RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped the unreadable proposal {0}: {1}", file,
               unreadable.getMessage());
         return Optional.empty();
      }
   }

   /** When the proposal of that file was first saved; its time when unreadable. */
   private Optional<Instant> submittedAt(Path file) throws IOException {
      Loaded known = loaded.get(file);
      if (known != null) {
         return Optional.of(known.submittedAt());
      }
      if (!Files.exists(file)) {
         return Optional.empty();
      }
      Optional<Instant> stored = read(file).flatMap(proposal -> {
         try {
            return Optional.of(proposal.submitted());
         } catch (RuntimeException unreadable) {
            return Optional.empty();
         }
      });
      return stored.isPresent() ? stored : Optional.of(Files.getLastModifiedTime(file).toInstant());
   }

   private static Optional<StoredProposal> read(Path file) {
      try {
         return Optional.of(JSON.readValue(Files.readString(file, StandardCharsets.UTF_8), StoredProposal.class));
      } catch (NoSuchFileException gone) {
         return Optional.empty();
      } catch (IOException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped the unreadable proposal {0}: {1}", file,
               unreadable.getMessage());
         return Optional.empty();
      }
   }

   private static void write(Path file, StoredProposal stored) throws IOException {
      Path written = file.resolveSibling(file.getFileName() + ".tmp");
      try (FileChannel channel = FileChannel.open(written, StandardOpenOption.CREATE, StandardOpenOption.WRITE,
            StandardOpenOption.TRUNCATE_EXISTING)) {
         ByteBuffer document = ByteBuffer.wrap(JSON.writeValueAsBytes(stored));
         while (document.hasRemaining()) {
            channel.write(document);
         }
         channel.force(true);
      }
      Files.move(written, file, StandardCopyOption.ATOMIC_MOVE, StandardCopyOption.REPLACE_EXISTING);
   }

   private FileChannel lockOf(TeamSpaceId teamSpaceId) throws IOException {
      Path lock = directory.resolve(teamSpaceId.value()).resolve(LOCK);
      Files.createDirectories(lock.getParent());
      return FileChannel.open(lock, StandardOpenOption.CREATE, StandardOpenOption.WRITE);
   }

   private List<Path> files(TeamSpaceId teamSpaceId) {
      Path proposals = directory.resolve(teamSpaceId.value()).resolve(PROPOSALS);
      if (!Files.isDirectory(proposals)) {
         return List.of();
      }
      try (Stream<Path> files = Files.list(proposals)) {
         return files.filter(file -> file.getFileName().toString().endsWith(SUFFIX)).sorted().toList();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot list the proposals in " + proposals, e);
      }
   }

   private Path file(TeamSpaceId teamSpaceId, ProposalId id) {
      return directory.resolve(teamSpaceId.value()).resolve(PROPOSALS).resolve(digest(id.value()) + SUFFIX);
   }

   private static String digest(String id) {
      try {
         return HexFormat.of()
               .formatHex(MessageDigest.getInstance("SHA-256").digest(id.getBytes(StandardCharsets.UTF_8)));
      } catch (NoSuchAlgorithmException e) {
         throw new IllegalStateException("SHA-256 is part of every Java runtime", e);
      }
   }

   /**
    * A proposal loaded from its file, when it was first saved, and that file's
    * version.
    */
   private record Loaded(Proposal proposal, Instant submittedAt, Version version) {
   }

   /** A proposal read from its file, before its version is known. */
   private record LoadedDraft(Proposal proposal, Instant submittedAt) {
      Loaded withVersion(Version version) {
         return new Loaded(proposal, submittedAt, version);
      }
   }

   /**
    * What changes each time a file is written: a save moves a new file in place,
    * so its key (its inode) changes, along with its time and size.
    */
   private record Version(Object key, Instant modified, long size) {
      static Optional<Version> of(Path file) {
         try {
            BasicFileAttributes attributes = Files.readAttributes(file, BasicFileAttributes.class);
            return Optional.of(new Version(Objects.requireNonNullElse(attributes.fileKey(), ""),
                  attributes.lastModifiedTime().toInstant(), attributes.size()));
         } catch (NoSuchFileException gone) {
            return Optional.empty();
         } catch (IOException e) {
            throw new UncheckedIOException("Cannot read the attributes of the proposal " + file, e);
         }
      }
   }
}
