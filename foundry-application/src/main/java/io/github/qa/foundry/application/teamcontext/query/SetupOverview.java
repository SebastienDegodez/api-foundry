package io.github.qa.foundry.application.teamcontext.query;

/**
 * Read Model of a team space's first launch (E5.6): whether it is still to run,
 * and the choices it recorded. Absent choices are null.
 */
public record SetupOverview(String teamSpace, boolean firstLaunch, String repository, String contractFiles,
      String delivery, String microcksUrl, boolean withoutMicrocks, boolean gitHubAppRequired, String ai) {
}
