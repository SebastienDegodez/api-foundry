package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * The text of a memory file revised by a promotion (E4.2): the value added as
 * one more list item, written like the last item of the file (its indentation
 * and its dash), every other line kept byte for byte and the file ending with a
 * line break of its own kind ({@code \r\n} when it has one); in a flow list
 * without items below it ({@code customer.id: [CUS-1]}, {@code []}), on one
 * line or several, the value added at the end of the list. A file created by a
 * promotion is {@code <field>:} then {@code   - <value>}.
 */
public record MemoryText(String value) {
   private static final Pattern ITEM = Pattern.compile("(?m)^([ \\t]*-[ \\t]+)");
   private static final Pattern FLOW = Pattern.compile("(?m)^[^#\\r\\n]*:[ \\t]*\\[([^\\]]*+)][ \\t]*$");
   private static final Pattern LAST_COMMENT = Pattern.compile("(?m)(?:^|[ \\t])#[^\\r\\n]*\\z");
   private static final String FIRST_ITEM = "  - ";

   /** The file a first promotion of this value creates. */
   public static MemoryText created(LearnedValue learned) {
      return new MemoryText(learned.field().name() + ":\n" + FIRST_ITEM + learned.value().yamlItem() + "\n");
   }

   /** This text with the value added as its last item. */
   public MemoryText adding(MemoryValue added) {
      return inFlowList(added).orElseGet(() -> asListItem(added));
   }

   private Optional<MemoryText> inFlowList(MemoryValue added) {
      Matcher flow = FLOW.matcher(value);
      return Optional.of(flow).filter(list -> !ITEM.matcher(value).find() && list.find())
            .map(list -> added(list.start(1), uncommented(list.group(1)), added));
   }

   /**
    * This text with the value written after these items of its flow list, which
    * start at that place.
    */
   private MemoryText added(int start, String items, MemoryValue added) {
      int end = start + items.length();
      return new MemoryText(value.substring(0, end) + separator(items) + added.yamlItem() + value.substring(end));
   }

   /**
    * The items without the comments that end them, so that a value is never
    * written inside a comment.
    */
   private static String uncommented(String items) {
      String trimmed = items.stripTrailing();
      Matcher comment = LAST_COMMENT.matcher(trimmed);
      return comment.find() ? uncommented(trimmed.substring(0, comment.start())) : trimmed;
   }

   /** Nothing in an empty list, a space after a last comma, else a comma. */
   private static String separator(String items) {
      return Optional.of(items.strip()).filter(listed -> !listed.isEmpty())
            .map(listed -> listed.endsWith(",") ? " " : ", ").orElse("");
   }

   private MemoryText asListItem(MemoryValue added) {
      String ending = Optional.of("\r\n").filter(value::contains).orElse("\n");
      String body = Optional.of(value).filter(text -> text.isEmpty() || text.endsWith("\n")).orElse(value + ending);
      return new MemoryText(body + lastItemPrefix() + added.yamlItem() + ending);
   }

   private String lastItemPrefix() {
      Matcher items = ITEM.matcher(value);
      return items.results().reduce((first, last) -> last).map(found -> found.group(1)).orElse(FIRST_ITEM);
   }
}
