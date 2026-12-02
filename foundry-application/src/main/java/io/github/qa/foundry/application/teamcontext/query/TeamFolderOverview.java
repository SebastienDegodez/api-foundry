package io.github.qa.foundry.application.teamcontext.query;

import java.util.List;

/**
 * Read model: the dictionaries of a team space, in file-name order, its
 * confidence threshold, written with two decimals, and the repositories it
 * allows (E5.3, §11 Isolation). A threshold {@code config.yaml} holds but that
 * is not one is given as written, marked not valid, so that it can be fixed.
 */
public record TeamFolderOverview(List<EditableDictionary> dictionaries, String confidenceThreshold,
      boolean confidenceThresholdValid, List<AllowedRepository> repositories) {

   /**
    * A dictionary: its file name, the field it targets, the number of its values
    * and its text as it is now.
    */
   public record EditableDictionary(String name, String field, int values, String text) {
   }

   /** A repository the team space allows, on its forge. */
   public record AllowedRepository(String forge, String name) {
   }
}
