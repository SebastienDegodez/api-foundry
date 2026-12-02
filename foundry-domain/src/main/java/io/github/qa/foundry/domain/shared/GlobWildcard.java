package io.github.qa.foundry.domain.shared;

/**
 * The wildcards of a glob: {@code ?} one character of a folder name, {@code *}
 * any number of them, {@code **} any number of characters across folders.
 */
enum GlobWildcard implements GlobToken {
   ONE_CHARACTER(false, false), IN_FOLDER(true, false), ACROSS_FOLDERS(true, true);

   private static final char SEPARATOR = '/';
   private final boolean repeats;
   private final boolean crossesFolders;

   GlobWildcard(boolean repeats, boolean crossesFolders) {
      this.repeats = repeats;
      this.crossesFolders = crossesFolders;
   }

   @Override
   public boolean accepts(char character) {
      return crossesFolders || character != SEPARATOR;
   }

   @Override
   public boolean repeats() {
      return repeats;
   }
}
