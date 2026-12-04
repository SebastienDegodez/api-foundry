package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.regex.Pattern;
import java.util.stream.Stream;

/**
 * One file of the team's promoted memory (E4.2, PRD §10 {@code memory/}): its
 * file name and its entries, the field it targets ({@code customer.id}) and its
 * values. It targets a field whose path, without its place in the example
 * ({@code request.body}, {@code response.body}, {@code request.parameters}) and
 * its array indexes, ends with its own field, segment by segment, ignoring
 * case: {@code customer.id} targets {@code request.body.customer.id} and
 * {@code response.body[0].customer.id}, not {@code request.body.id}.
 */
public record MemoryFile(String file, DictionaryEntries entries) {
   private static final Pattern PLACE = Pattern.compile("^(?:request\\.parameters|request\\.body|response\\.body)");
   private static final Pattern INDEXES = Pattern.compile("\\[\\d+]");

   public MemoryFile(String file, String field, List<String> values) {
      this(file, new DictionaryEntries(field, values));
   }

   boolean targets(ValueField valueField) {
      List<String> path = segments(
            PLACE.matcher(INDEXES.matcher(valueField.path().text()).replaceAll("")).replaceFirst(""));
      List<String> field = segments(entries.field());
      return !field.isEmpty() && path.size() >= field.size()
            && path.subList(path.size() - field.size(), path.size()).equals(field);
   }

   /** The source text a value is drawn with: {@code memory <file>}. */
   String source() {
      return ValueOrigin.memory(file).source();
   }

   /** One of its values of the field's type, drawn with these draws. */
   Optional<ResolvedValue> valueFor(ValueField valueField, Draws draws) {
      return entries.valueFor(valueField, draws).map(value -> new ResolvedValue(value, ValueOrigin.memory(file)));
   }

   /** Every value of the field's type, in the order these draws give. */
   Stream<ResolvedValue> valuesFor(ValueField valueField, Draws draws) {
      return entries.valuesFor(valueField, draws).map(value -> new ResolvedValue(value, ValueOrigin.memory(file)));
   }

   private static List<String> segments(String dotted) {
      return Arrays.stream(dotted.toLowerCase(Locale.ROOT).split("\\.")).map(String::strip)
            .filter(segment -> !segment.isEmpty()).toList();
   }
}
