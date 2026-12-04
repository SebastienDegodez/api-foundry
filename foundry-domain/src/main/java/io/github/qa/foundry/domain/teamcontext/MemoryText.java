package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * The text of a memory file revised by a promotion (E4.2): the value added as
 * one more list item, written like the last item of the file (its indentation
 * and its dash), every other line kept byte for byte and the file ending with a
 * line break of its own kind ({@code \r\n} when it has one). A file created by
 * a promotion is {@code <field>:} then {@code   - <value>}.
 */
public record MemoryText(String value) {
   private static final Pattern ITEM = Pattern.compile("(?m)^([ \\t]*-[ \\t]+)");
   private static final String FIRST_ITEM = "  - ";

   /** The file a first promotion of this value creates. */
   public static MemoryText created(LearnedValue learned) {
      return new MemoryText(learned.field().name() + ":\n" + FIRST_ITEM + learned.value().yamlItem() + "\n");
   }

   /** This text with the value added as its last item. */
   public MemoryText adding(MemoryValue added) {
      String ending = Optional.of("\r\n").filter(value::contains).orElse("\n");
      String body = Optional.of(value).filter(text -> text.isEmpty() || text.endsWith("\n")).orElse(value + ending);
      return new MemoryText(body + lastItemPrefix() + added.yamlItem() + ending);
   }

   private String lastItemPrefix() {
      Matcher items = ITEM.matcher(value);
      return items.results().reduce((first, last) -> last).map(found -> found.group(1)).orElse(FIRST_ITEM);
   }
}
