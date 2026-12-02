package io.github.qa.foundry.domain.proposal;

/** A text the checks read for secrets: a file or a part of the pull request. */
record ScannedText(DocumentPath path, DocumentText text) {
   ScannedText(String path, String text) {
      this(new DocumentPath(path), new DocumentText(text));
   }
}
