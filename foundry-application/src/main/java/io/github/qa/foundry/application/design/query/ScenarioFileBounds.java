package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.FeatureDocument;
import java.util.List;

/**
 * The bounds of the feature files a person sends (§11 Innocuité, E1.3): at most
 * {@value #MOST_FILES} files of at most {@value #LONGEST_FILE} characters each,
 * the bounds of the workflows from Gherkin, checked before any file is parsed.
 */
public final class ScenarioFileBounds {
   public static final int MOST_FILES = 20;
   public static final int LONGEST_FILE = 256 * 1024;

   private ScenarioFileBounds() {
   }

   /** The files, when there are not too many and none is too long. */
   public static List<FeatureDocument> bounded(List<FeatureDocument> features) {
      if (features.size() > MOST_FILES) {
         throw new TooManyScenarioFiles(MOST_FILES);
      }
      features.forEach(ScenarioFileBounds::bounded);
      return features;
   }

   /** The file, when it is not too long. */
   public static FeatureDocument bounded(FeatureDocument feature) {
      if (feature.content().length() > LONGEST_FILE) {
         throw new ScenarioFileTooLong(feature.path(), LONGEST_FILE);
      }
      return feature;
   }
}
