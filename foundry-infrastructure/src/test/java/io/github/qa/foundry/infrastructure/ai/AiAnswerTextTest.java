package io.github.qa.foundry.infrastructure.ai;

import static org.junit.jupiter.api.Assertions.assertEquals;

import com.fasterxml.jackson.databind.JsonNode;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The answer of an AI engine, untrusted (E4.5, E4.1): a value per gap, plain or
 * in an object naming the skill that shaped it; a skill name only when it is a
 * text of at most 64 characters.
 */
class AiAnswerTextTest {
   @Test
   void aValueIsPlainOrHeldUnderValueWithTheSkillItNames() {
      JsonNode answer = AiAnswerText.jsonObject("""
            {"1": "plain", "2": {"value": 12.50, "skill": "acme-contract-numbers"}, "3": {"skill": "no-value"},
             "4": {"value": {"nested": 1}, "skill": "s"}, "5": {"value": false, "skill": ["list"]},
             "6": {"value": "x", "skill": "%s"}}""".formatted("s".repeat(65))).orElseThrow();

      assertEquals(List.of(Optional.of("\"plain\""), Optional.of("12.50"), Optional.empty(), Optional.empty(),
            Optional.of("false"), Optional.of("\"x\""), Optional.empty()), AiAnswerText.values(answer, 7));
      assertEquals(List.of(Optional.empty(), Optional.of("acme-contract-numbers"), Optional.of("no-value"),
            Optional.of("s"), Optional.empty(), Optional.empty(), Optional.empty()), AiAnswerText.skills(answer, 7));
   }

   @Test
   void aSkillNameOfSixtyFourCharactersIsRead() {
      JsonNode answer = AiAnswerText.jsonObject("{\"1\": {\"value\": 1, \"skill\": \"%s\"}}".formatted("s".repeat(64)))
            .orElseThrow();

      assertEquals(List.of(Optional.of("s".repeat(64))), AiAnswerText.skills(answer, 1));
   }
}
