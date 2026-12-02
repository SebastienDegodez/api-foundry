package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.PullRequestWording;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.PullRequestWriter;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * The pull request description of a proposal, in its team space's language
 * (E1.10, E1.20, E1.21): read by the preview and the web page, written into the
 * approved snapshot when nobody edited it, and carried as it is by a pull
 * request or the CLI. One writer for every reader.
 */
public final class PullRequestDescriptions {
   private final PullRequestLanguages languages;
   private final PullRequestMarkdown markdown;

   public PullRequestDescriptions(PullRequestLanguages languages, PullRequestWording wording, ReviewPage reviewPage) {
      this.languages = languages;
      this.markdown = new PullRequestMarkdown(wording, reviewPage);
   }

   /** The description as it stands: the person's or frozen text, or Foundry's. */
   public PullRequestDescription describe(Proposal proposal, TeamSpaceId teamSpace) {
      PullRequestDescriptionBuilder builder = new PullRequestDescriptionBuilder();
      proposal.describeTo(builder);
      return builder.build(languages.of(teamSpace), markdown);
   }

   /** Writes the text Foundry generates for a proposal of that team space. */
   public PullRequestWriter writer(TeamSpaceId teamSpace) {
      return proposal -> {
         PullRequestDescriptionBuilder builder = new PullRequestDescriptionBuilder();
         proposal.describeTo(builder);
         return builder.generated(languages.of(teamSpace), markdown);
      };
   }
}
