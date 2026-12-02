package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.api.Test;

/** A text is named as Git names its blob ({@code git hash-object}). */
class BlobIdTest {
   @Test
   void isTheIdentityGitGivesTheText() {
      assertEquals(new BlobId("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391"), BlobId.of(""));
      assertEquals(new BlobId("ce013625030ba8dba906f756967f9e9ca394464a"), BlobId.of("hello\n"));
   }

   // The length Git counts is that of the UTF-8 bytes, not of the characters
   @Test
   void countsTheBytesOfTheText() {
      assertEquals(new BlobId("c6003325155f475bd7c87731607525dce73be9cf"), BlobId.of("é\n"));
   }
}
