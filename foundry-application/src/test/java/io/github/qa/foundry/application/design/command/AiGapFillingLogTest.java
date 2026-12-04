package io.github.qa.foundry.application.design.command;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.api.Test;

/**
 * A refused skill's file as the log names it (E4.1, §11 Audit): a file name
 * never forges a log line.
 */
class AiGapFillingLogTest {
   @Test
   void controlCharactersAndLineSeparatorsOfAFileNameAreWrittenAsQuestionMarks() {
      assertEquals(".foundry/skills/a?b?c?d?e?f/SKILL.md",
            AiGapFilling.printable(".foundry/skills/a\nb\rc\u001bd\u0085e f/SKILL.md"));
      assertEquals(".foundry/skills/payments-iban-rules/SKILL.md",
            AiGapFilling.printable(".foundry/skills/payments-iban-rules/SKILL.md"));
   }
}
