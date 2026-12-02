package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.core.JsonParser;
import com.fasterxml.jackson.core.JsonToken;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import com.fasterxml.jackson.dataformat.yaml.YAMLParser;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.io.IOException;
import java.util.ArrayList;
import java.util.List;

/**
 * Translates the text of a dictionary file into a {@link TeamDictionary}
 * (teamcontext.md § Gateway). A CSV has one column: its first non-blank line
 * names the targeted field, each next non-blank line is one value, trimmed, a
 * value between double quotes taken without them ({@code ""} for a quote). A
 * YAML file maps one key, the targeted field, to a list of scalars; an empty
 * item ({@code ~}, {@code null} or nothing) is skipped like a blank CSV line.
 * Any other shape, an alias ({@code *name}) included, is refused with
 * {@link DictionaryNotReadable}.
 */
final class DictionaryFiles {
   private static final String BYTE_ORDER_MARK = "﻿";
   private static final String QUOTE = "\"";

   private DictionaryFiles() {
   }

   static TeamDictionary csv(DictionaryName name, String content) {
      List<String> cells = content.replace(BYTE_ORDER_MARK, "").lines().map(String::trim)
            .filter(line -> !line.isEmpty()).map(line -> cell(name, line)).toList();
      if (cells.isEmpty()) {
         throw new DictionaryNotReadable(name);
      }
      return new TeamDictionary(name, cells.getFirst(), cells.subList(1, cells.size()));
   }

   /**
    * Reads the YAML tokens themselves, so that a scalar keeps its text as written
    * ({@code 9.90} stays {@code 9.90}).
    */
   static TeamDictionary yaml(DictionaryName name, YAMLFactory yaml, String content) {
      try (YAMLParser parser = yaml.createParser(content)) {
         expect(name, parser, JsonToken.START_OBJECT);
         expect(name, parser, JsonToken.FIELD_NAME);
         String field = parser.currentName();
         expect(name, parser, JsonToken.START_ARRAY);
         List<String> values = new ArrayList<>();
         for (JsonToken token = parser.nextToken(); token != JsonToken.END_ARRAY; token = parser.nextToken()) {
            if (token == null || !token.isScalarValue() || parser.isCurrentAlias()) {
               throw new DictionaryNotReadable(name);
            }
            if (token != JsonToken.VALUE_NULL) {
               values.add(parser.getText());
            }
         }
         expect(name, parser, JsonToken.END_OBJECT);
         if (parser.nextToken() != null) {
            throw new DictionaryNotReadable(name);
         }
         return new TeamDictionary(name, field, values);
      } catch (IOException unreadable) {
         throw new DictionaryNotReadable(name);
      }
   }

   private static void expect(DictionaryName name, JsonParser parser, JsonToken expected) throws IOException {
      if (parser.nextToken() != expected) {
         throw new DictionaryNotReadable(name);
      }
   }

   /** One CSV cell: a quoted text, or a text without comma. */
   private static String cell(DictionaryName name, String line) {
      if (line.length() > 1 && line.startsWith(QUOTE) && line.endsWith(QUOTE)) {
         String inner = line.substring(1, line.length() - 1);
         if (inner.replace("\"\"", "").contains(QUOTE)) {
            throw new DictionaryNotReadable(name);
         }
         return inner.replace("\"\"", QUOTE);
      }
      if (line.contains(",") || line.contains(QUOTE)) {
         throw new DictionaryNotReadable(name);
      }
      return line;
   }
}
