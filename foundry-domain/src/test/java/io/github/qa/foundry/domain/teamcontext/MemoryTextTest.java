package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.api.Test;

/**
 * A memory file revised by a promotion (E4.2): one more list item written like
 * its last one, every other line kept byte for byte; a new file holding one key
 * and one item.
 */
class MemoryTextTest {
   @Test
   void aNewFileHoldsTheFieldAndTheValue() {
      assertEquals(new MemoryText("order.status:\n  - SOLD_OUT\n"),
            MemoryText.created(LearnedValue.named("order.status", "SOLD_OUT").orElseThrow()));
      assertEquals(new MemoryText("order.status:\n  - \"SOLD OUT\"\n"),
            MemoryText.created(LearnedValue.named("order.status", "SOLD OUT").orElseThrow()));
   }

   @Test
   void theValueIsAddedLikeTheLastItem() {
      assertEquals(new MemoryText("customer.id:\n  - CUS-10001\n  - CUS-20931\n"),
            new MemoryText("customer.id:\n  - CUS-10001\n").adding(new MemoryValue("CUS-20931")));
      assertEquals(new MemoryText("# ids\ncustomer.id:\n- CUS-1\n\t-  CUS-2\n\t-  CUS-3\n"),
            new MemoryText("# ids\ncustomer.id:\n- CUS-1\n\t-  CUS-2\n").adding(new MemoryValue("CUS-3")));
   }

   @Test
   void theFileKeepsItsLineEndingAndALastLineWithoutOne() {
      assertEquals(new MemoryText("customer.id:\r\n  - CUS-1\r\n  - CUS-2\r\n"),
            new MemoryText("customer.id:\r\n  - CUS-1\r\n").adding(new MemoryValue("CUS-2")));
      assertEquals(new MemoryText("customer.id:\n  - CUS-1\n  - CUS-2\n"),
            new MemoryText("customer.id:\n  - CUS-1").adding(new MemoryValue("CUS-2")));
   }

   @Test
   void aFileWithoutItemsTakesTheFirstItemShape() {
      assertEquals(new MemoryText("  - CUS-2\n"), new MemoryText("").adding(new MemoryValue("CUS-2")));
      assertEquals(new MemoryText("# ids\n  - CUS-2\n"), new MemoryText("# ids\n").adding(new MemoryValue("CUS-2")));
   }

   // A flow list gets the value at its end, every other byte kept
   @Test
   void aFlowListGetsTheValueAtItsEnd() {
      assertEquals(new MemoryText("customer.id: [CUS-2]\n"),
            new MemoryText("customer.id: []\n").adding(new MemoryValue("CUS-2")));
      assertEquals(new MemoryText("# ids\r\ncustomer.id: [CUS-1, \"a b\", CUS-2]  \r\n"),
            new MemoryText("# ids\r\ncustomer.id: [CUS-1, \"a b\"]  \r\n").adding(new MemoryValue("CUS-2")));
      assertEquals(new MemoryText("customer.id: [x]\n  - CUS-1\n  - CUS-2\n"),
            new MemoryText("customer.id: [x]\n  - CUS-1\n").adding(new MemoryValue("CUS-2")));
   }

   @Test
   void aFlowListOverSeveralLinesGetsTheValueAtItsEnd() {
      assertEquals(new MemoryText("customer.id: [\n  CUS-1,\n  CUS-2, CUS-3\n]\n"),
            new MemoryText("customer.id: [\n  CUS-1,\n  CUS-2\n]\n").adding(new MemoryValue("CUS-3")));
      assertEquals(new MemoryText("customer.id: [\r\n  CUS-1, CUS-3\r\n]\r\n"),
            new MemoryText("customer.id: [\r\n  CUS-1,\r\n]\r\n").adding(new MemoryValue("CUS-3")));
      assertEquals(new MemoryText("customer.id: [CUS-3\n]\n"),
            new MemoryText("customer.id: [\n]\n").adding(new MemoryValue("CUS-3")));
   }

   @Test
   void aValueIsNeverWrittenInsideTheCommentsThatEndAFlowList() {
      assertEquals(new MemoryText("customer.id: [\n  CUS-1, CUS-3 # legacy\n]\n"),
            new MemoryText("customer.id: [\n  CUS-1, # legacy\n]\n").adding(new MemoryValue("CUS-3")));
      assertEquals(new MemoryText("customer.id: [\n  CUS-1, CUS-3 # a\n  # b\n]\n"),
            new MemoryText("customer.id: [\n  CUS-1, # a\n  # b\n]\n").adding(new MemoryValue("CUS-3")));
      assertEquals(new MemoryText("customer.id: [CUS-3 # none yet\n  ]\n"),
            new MemoryText("customer.id: [ # none yet\n  ]\n").adding(new MemoryValue("CUS-3")));
   }
}
