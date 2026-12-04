package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * A path pattern ({@code /orders/{orderId}}): fixed segments and named
 * parameters, each name once (E2.8).
 */
public record PathPattern(List<PatternSegment> segments) {
   private static final String SEPARATOR = "/";
   private static final Pattern PARAMETER = Pattern.compile("\\{([^{}/]*)}");
   private static final Pattern BRACES = Pattern.compile("[{}]");

   public PathPattern {
      segments = List.copyOf(segments);
   }

   /**
    * The pattern a text writes, its parameters named with that origin; refused
    * with {@link PathPatternInvalid} unless it starts with {@code /}, writes each
    * parameter {@code {name}} with a valid name, and uses each name once.
    */
   public static PathPattern parse(String text, NamingOrigin origin) {
      if (!text.startsWith(SEPARATOR) || duplicateNames(text)) {
         throw new PathPatternInvalid(text);
      }
      return new PathPattern(
            Arrays.stream(text.split(SEPARATOR, -1)).map(segment -> segmentOf(segment, origin, text)).toList());
   }

   private static PatternSegment segmentOf(String segment, NamingOrigin origin, String text) {
      Matcher parameter = PARAMETER.matcher(segment);
      if (parameter.matches() && ParameterName.valid(parameter.group(1))) {
         return new NamedSegment(new ParameterName(parameter.group(1)), origin);
      }
      if (BRACES.matcher(segment).find()) {
         throw new PathPatternInvalid(text);
      }
      return new FixedSegment(new PathSegment(segment));
   }

   private static boolean duplicateNames(String text) {
      List<String> names = PARAMETER.matcher(text).results().map(result -> result.group(1)).toList();
      return names.stream().distinct().count() < names.size();
   }

   /** As people write it: {@code /orders/{orderId}}. */
   public String text() {
      return segments.stream().map(PatternSegment::text).collect(Collectors.joining(SEPARATOR));
   }

   /** Its parameters, in path order. */
   public List<NamedSegment> namedSegments() {
      return segments.stream().flatMap(segment -> segment.named().stream()).toList();
   }

   /**
    * Whether the path fits it: as many segments, each fixed segment equal, each
    * parameter one non-empty segment.
    */
   public boolean fits(ObservedPath path) {
      PathSegments observed = path.segments();
      return observed.count() == segments.size()
            && IntStream.range(0, segments.size()).allMatch(index -> segments.get(index).fits(observed.at(index)));
   }

   int namedCount() {
      return namedSegments().size();
   }

   /**
    * Whether this pattern may stand for the proposed one in a person's correction:
    * as many segments, each fixed one unchanged, each parameter renamed or written
    * as its fixed segment, no name generic (E2.12).
    */
   boolean corrects(PathPattern proposed) {
      return proposed.segments.size() == segments.size()
            && IntStream.range(0, segments.size())
                  .allMatch(index -> segments.get(index).corrects(proposed.segments.get(index)))
            && namedSegments().stream().noneMatch(segment -> segment.name().generic());
   }

   /**
    * The same pattern, a name it already used followed by its rank
    * ({@code {cartId2}}).
    */
   PathPattern withDistinctNames() {
      return new PathPattern(IntStream.range(0, segments.size()).mapToObj(this::distinctAt).toList());
   }

   private PatternSegment distinctAt(int index) {
      PatternSegment segment = segments.get(index);
      long earlier = segments.subList(0, index).stream().flatMap(before -> before.named().stream())
            .filter(before -> segment.named().map(NamedSegment::name).map(before.name()::equals).orElse(false)).count();
      return Optional.of(segment).filter(unranked -> earlier == 0).orElseGet(
            () -> segment.named().map(named -> (PatternSegment) named.ranked((int) earlier + 1)).orElse(segment));
   }
}
