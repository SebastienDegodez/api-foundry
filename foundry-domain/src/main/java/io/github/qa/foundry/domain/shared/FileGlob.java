package io.github.qa.foundry.domain.shared;

import java.util.BitSet;
import java.util.List;
import java.util.stream.Stream;

/**
 * One alternative of a {@link ContractFilePattern}, its braces expanded, as
 * tokens. It matches a path by following every token the path may have reached
 * so far at once, never by backtracking: the cost is the length of the path
 * times the number of tokens, whatever the wildcards.
 */
record FileGlob(List<GlobToken> tokens) {
   FileGlob {
      tokens = List.copyOf(tokens);
   }

   /**
    * The globs a pattern stands for, one per choice of its groups {@code {a,b}},
    * at most {@code limit}. A group left open, a group in a group, too many
    * choices, or a token {@link GlobReader} refuses, is an
    * {@link IllegalArgumentException}.
    */
   static List<FileGlob> of(String pattern, int limit) {
      return alternatives(pattern, limit).stream().map(GlobReader::new).map(GlobReader::tokens).map(FileGlob::new)
            .toList();
   }

   boolean matches(String path) {
      BitSet reached = closure(start());
      for (int index = 0; index < path.length() && !reached.isEmpty(); index++) {
         reached = closure(step(reached, path.charAt(index)));
      }
      return reached.get(tokens.size());
   }

   private static BitSet start() {
      BitSet start = new BitSet();
      start.set(0);
      return start;
   }

   private BitSet step(BitSet reached, char character) {
      BitSet next = new BitSet();
      reached.stream().filter(state -> state < tokens.size() && tokens.get(state).accepts(character))
            .forEach(state -> next.set(tokens.get(state).repeats() ? state : state + 1));
      return next;
   }

   /**
    * A wildcard that repeats may also match nothing: the token after it is reached
    * too.
    */
   private BitSet closure(BitSet reached) {
      for (int state = reached.nextSetBit(0); state >= 0
            && state < tokens.size(); state = reached.nextSetBit(state + 1)) {
         reached.set(state + 1, reached.get(state + 1) || tokens.get(state).repeats());
      }
      return reached;
   }

   private static List<String> alternatives(String text, int limit) {
      int open = text.indexOf('{');
      if (open < 0) {
         return List.of(text);
      }
      int close = text.indexOf('}', open);
      if (close == -1 || text.substring(open + 1, close).indexOf('{') >= 0) {
         throw new IllegalArgumentException("a group {a,b} is closed by } and holds no group");
      }
      List<String> rests = alternatives(text.substring(close + 1), limit);
      String[] choices = text.substring(open + 1, close).split(",", -1);
      if ((long) choices.length * rests.size() > limit) {
         throw new IllegalArgumentException("a pattern stands for at most " + limit + " globs");
      }
      String head = text.substring(0, open);
      return Stream.of(choices).flatMap(choice -> rests.stream().map(rest -> head + choice + rest)).toList();
   }
}
