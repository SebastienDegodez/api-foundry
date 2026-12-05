package io.github.qa.foundry.infrastructure.persistence.proposal;

import com.fasterxml.jackson.annotation.JsonInclude;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.proposal.port.KeptProposals;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalChangedMeanwhile;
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
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.time.Clock;
import java.time.Instant;
import java.util.Collections;
import java.util.Comparator;
import java.util.HexFormat;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.WeakHashMap;
import java.util.stream.Stream;

/**
 * The proposals of every team space, kept on disk so that they survive a
 * restart and every replica sharing the directory serves the same ones
 * (EP-008-S06, PRD §11 Scalability): one JSON document per proposal in
 * {@code <directory>/<team space>/proposals/<SHA-256 of its id>.json}, with the
 * time it was first saved, from which its retention counts (H3).
 * <p>
 * Each load reads the document and rebuilds a proposal of its own, and
 * remembers the digest of what it read. A save, under an exclusive lock of
 * {@code <team space>/proposals.lock}, refuses with
 * {@link ProposalChangedMeanwhile} a proposal whose document changed or
 * disappeared since it was loaded, on this replica or another: a change is
 * never lost silently, nor an approval undone. A proposal never loaded (a
 * submission) is written as it is. The next document is written beside the
 * former and moved in place atomically: a reader sees the former or the next
 * document whole, a crash while writing keeps the former. A document it cannot
 * read is skipped with a warning. A team space reads only its own proposals
 * (P-I4, §11 Isolation).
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
   /** The digest of the document each proposal was loaded from, by identity. */
   private final Map<Proposal, String> loadedFrom = Collections.synchronizedMap(new WeakHashMap<>());

   public FileProposalStore(Path directory, Clock clock) {
      this.directory = directory;
      this.clock = clock;
   }

   @Override
   public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
      return load(file(teamSpaceId, id)).map(Loaded::proposal)
            .filter(proposal -> proposal.isIdentifiedBy(id, teamSpaceId));
   }

   @Override
   public void save(Proposal proposal) {
      StoredProposal stored = StoredProposal.of(proposal, Instant.EPOCH);
      TeamSpaceId teamSpaceId = new TeamSpaceId(stored.teamSpace());
      Path file = file(teamSpaceId, new ProposalId(stored.id()));
      Optional<String> loaded = Optional.ofNullable(loadedFrom.get(proposal));
      try {
         Files.createDirectories(file.getParent());
         synchronized (this) {
            try (FileChannel guard = lockOf(teamSpaceId); FileLock lock = guard.lock()) {
               Optional<byte[]> current = bytes(file);
               if (loaded.isPresent() && !current.map(FileProposalStore::digest).equals(loaded)) {
                  throw new ProposalChangedMeanwhile();
               }
               Instant submittedAt = current.flatMap(content -> parsed(file, content))
                     .flatMap(FileProposalStore::submission).orElseGet(clock::instant);
               byte[] written = JSON.writeValueAsBytes(stored.submittedOn(submittedAt));
               write(file, written);
               loadedFrom.put(proposal, digest(written));
            }
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot save the proposal " + file, e);
      }
   }

   @Override
   public List<Proposal> allIn(TeamSpaceId teamSpaceId) {
      return files(teamSpaceId).stream().flatMap(file -> load(file).stream())
            .filter(kept -> kept.proposal().belongsTo(teamSpaceId)).sorted(Comparator.comparing(Loaded::submittedAt))
            .map(Loaded::proposal).toList();
   }

   @Override
   public List<TeamSpaceId> teamSpaces() {
      if (!Files.isDirectory(directory)) {
         return List.of();
      }
      try (Stream<Path> spaces = Files.list(directory)) {
         return spaces.filter(space -> Files.isDirectory(space.resolve(PROPOSALS))).sorted()
               .flatMap(space -> teamSpace(space).stream()).toList();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot list the team spaces holding proposals in " + directory, e);
      }
   }

   @Override
   public void forgetSubmittedBefore(TeamSpaceId teamSpaceId, Instant oldestKept) {
      List<Path> files = files(teamSpaceId);
      if (files.isEmpty()) {
         return;
      }
      synchronized (this) {
         try (FileChannel guard = lockOf(teamSpaceId); FileLock lock = guard.lock()) {
            for (Path file : files) {
               if (submittedAt(file).filter(submitted -> submitted.isBefore(oldestKept)).isPresent()) {
                  Files.deleteIfExists(file);
               }
            }
         } catch (IOException e) {
            throw new UncheckedIOException("Cannot forget the expired proposals of " + teamSpaceId.value(), e);
         }
      }
   }

   private Optional<Loaded> load(Path file) {
      Optional<byte[]> content = bytes(file);
      Optional<Loaded> loaded = content.flatMap(read -> parsed(file, read)).flatMap(stored -> rebuilt(file, stored));
      loaded.ifPresent(kept -> loadedFrom.put(kept.proposal(), digest(content.orElseThrow())));
      return loaded;
   }

   private static Optional<Loaded> rebuilt(Path file, StoredProposal stored) {
      try {
         return Optional.of(new Loaded(stored.proposal(), stored.submitted()));
      } catch (RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped the unreadable proposal {0}: {1}", file,
               unreadable.getMessage());
         return Optional.empty();
      }
   }

   /** When the proposal of that file was first saved; its time when unreadable. */
   private static Optional<Instant> submittedAt(Path file) throws IOException {
      Optional<byte[]> content = bytes(file);
      if (content.isEmpty()) {
         return Optional.empty();
      }
      Optional<Instant> stored = parsed(file, content.get()).flatMap(FileProposalStore::submission);
      return stored.isPresent() ? stored : Optional.of(Files.getLastModifiedTime(file).toInstant());
   }

   private static Optional<Instant> submission(StoredProposal stored) {
      try {
         return Optional.of(stored.submitted());
      } catch (RuntimeException unreadable) {
         return Optional.empty();
      }
   }

   private static Optional<byte[]> bytes(Path file) {
      try {
         return Optional.of(Files.readAllBytes(file));
      } catch (NoSuchFileException gone) {
         return Optional.empty();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the proposal " + file, e);
      }
   }

   private static Optional<StoredProposal> parsed(Path file, byte[] content) {
      try {
         return Optional.of(JSON.readValue(new String(content, StandardCharsets.UTF_8), StoredProposal.class));
      } catch (IOException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped the unreadable proposal {0}: {1}", file,
               unreadable.getMessage());
         return Optional.empty();
      }
   }

   private static void write(Path file, byte[] content) throws IOException {
      Path written = file.resolveSibling(file.getFileName() + ".tmp");
      try {
         try (FileChannel channel = FileChannel.open(written, StandardOpenOption.CREATE, StandardOpenOption.WRITE,
               StandardOpenOption.TRUNCATE_EXISTING)) {
            ByteBuffer document = ByteBuffer.wrap(content);
            while (document.hasRemaining()) {
               channel.write(document);
            }
            channel.force(true);
         }
         Files.move(written, file, StandardCopyOption.ATOMIC_MOVE, StandardCopyOption.REPLACE_EXISTING);
      } finally {
         Files.deleteIfExists(written);
      }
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

   private static Optional<TeamSpaceId> teamSpace(Path space) {
      try {
         return Optional.of(new TeamSpaceId(space.getFileName().toString()));
      } catch (IllegalArgumentException notATeamSpace) {
         LOG.log(System.Logger.Level.WARNING, "Skipped {0}, which names no team space", space);
         return Optional.empty();
      }
   }

   private Path file(TeamSpaceId teamSpaceId, ProposalId id) {
      return directory.resolve(teamSpaceId.value()).resolve(PROPOSALS)
            .resolve(digest(id.value().getBytes(StandardCharsets.UTF_8)) + SUFFIX);
   }

   private static String digest(byte[] content) {
      try {
         return HexFormat.of().formatHex(MessageDigest.getInstance("SHA-256").digest(content));
      } catch (NoSuchAlgorithmException e) {
         throw new IllegalStateException("SHA-256 is part of every Java runtime", e);
      }
   }

   /** A proposal rebuilt from its file, and when it was first saved. */
   private record Loaded(Proposal proposal, Instant submittedAt) {
   }
}
