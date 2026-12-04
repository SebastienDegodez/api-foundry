package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.Language;

/**
 * Port of the words of the pull request of a team folder change in a language
 * (E5.3, E1.21): the entry point owns the message files.
 */
public interface TeamFolderWording {
   /** « foundry: edit .foundry/config.yaml ». */
   String title(Language language, String path);

   /** « Edited in Foundry by Claire: 1 line added, 0 removed. » */
   String body(Language language, String author, int addedLines, int removedLines);

   /**
    * « Warning: .foundry/dictionaries/test-logins.yaml holds a value that looks
    * like a credential (password); check it is a test value. »: a flag of the
    * no-secret check, added to the body so that the reviewers see it (E1.10).
    */
   String flagged(Language language, String path, String kind);
}
