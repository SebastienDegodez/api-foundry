package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.Language;

/**
 * Port of the words of a pull request description in a language (E1.21): the
 * entry point owns the message files, the core lays the description out.
 */
public interface PullRequestWording {
   /** « Examples for API Pastry 2.0 ». */
   String title(Language language, String api);

   /** « 4 examples for API Pastry 2.0. » */
   String summary(Language language, int examples, String api);

   /** « Files ». */
   String filesHeading(Language language);

   /** « Breaking (1) ». */
   String groupHeading(Language language, Severity severity, int changes);

   /** « Cut to fit GitHub: the review page shows every change. » */
   String truncated(Language language);
}
