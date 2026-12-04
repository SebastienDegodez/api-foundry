package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.api.Test;

/** Each list item of a team folder file read beside its key (E1.10). */
class KeyedTextTest {
   @Test
   void eachItemIsWrittenBesideItsKey() {
      assertEquals("a:\n  - 1\n- 2\nb: [3, 4]\n# c:\n\na: 1\na: 2\nb: 3\nb: 4",
            new KeyedText("a:\n  - 1\n- 2\nb: [3, 4]\n# c:\n").withItemsBesideTheirKeys());
   }

   @Test
   void aTextWithoutKeyOrItemIsKept() {
      assertEquals("name\nEclair\n", new KeyedText("name\nEclair").withItemsBesideTheirKeys());
      assertEquals("b: []\n", new KeyedText("b: []").withItemsBesideTheirKeys());
      assertEquals("- 1\n: 1", new KeyedText("- 1").withItemsBesideTheirKeys());
   }
}
