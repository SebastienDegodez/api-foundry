package io.github.qa.foundry.application.feature.deliverypreview;

import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.PullRequestWording;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.proposal.query.PullRequestDescriptions;
import io.github.qa.foundry.application.proposal.query.ReviewPage;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.Language;
import java.net.URI;

/**
 * The delivery gate of the core tests: the pull request is worded as the
 * message files of the entry point word it (French and English), and its review
 * links point to {@link #REVIEW_PAGE}.
 */
public final class DeliveryGates {
   public static final ReviewPage REVIEW_PAGE = new ReviewPage(URI.create("https://foundry.test/review"));
   public static final RejectionFilter KEEP_FILES = (files, rejected) -> files;

   private DeliveryGates() {
   }

   /** A gate where every team space writes its pull requests in that language. */
   public static DeliveryGate gate(RejectionFilter filter, Language language, DeliveryChecks checks) {
      return new DeliveryGate(filter, descriptions(teamSpace -> language), checks);
   }

   public static DeliveryGate gate(RejectionFilter filter, DeliveryChecks checks) {
      return gate(filter, Language.ENGLISH, checks);
   }

   public static PullRequestDescriptions descriptions(PullRequestLanguages languages) {
      return new PullRequestDescriptions(languages, new BundleWording(), REVIEW_PAGE);
   }

   /** The words of the message files, in French and English. */
   private static final class BundleWording implements PullRequestWording {
      @Override
      public String title(Language language, String api) {
         return french(language) ? "Exemples pour " + api : "Examples for " + api;
      }

      @Override
      public String summary(Language language, int examples, String api) {
         return french(language) ? examples + " exemples pour " + api + "." : examples + " examples for " + api + ".";
      }

      @Override
      public String filesHeading(Language language) {
         return french(language) ? "Fichiers" : "Files";
      }

      @Override
      public String groupHeading(Language language, Severity severity, int changes) {
         if (severity == Severity.BREAKING) {
            return (french(language) ? "Cassant (" : "Breaking (") + changes + ")";
         }
         return "Compatible (" + changes + ")";
      }

      @Override
      public String truncated(Language language) {
         return french(language)
               ? "Coupé pour tenir dans GitHub : la page de revue montre chaque changement."
               : "Cut to fit GitHub: the review page shows every change.";
      }

      private static boolean french(Language language) {
         return language == Language.FRENCH;
      }
   }
}
