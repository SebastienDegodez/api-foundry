package io.github.qa.foundry.domain.proposal;

import java.util.Iterator;
import java.util.List;
import java.util.stream.Stream;

/** The files a proposal delivers, in submission order. */
public final class ProposedFiles implements Iterable<ProposedFile> {
   private final List<ProposedFile> files;

   public ProposedFiles(List<ProposedFile> files) {
      this.files = List.copyOf(files);
   }

   /** The repository paths of the files, in submission order. */
   public List<String> paths() {
      return files.stream().map(ProposedFile::path).toList();
   }

   public Stream<ProposedFile> stream() {
      return files.stream();
   }

   @Override
   public Iterator<ProposedFile> iterator() {
      return files.iterator();
   }
}
