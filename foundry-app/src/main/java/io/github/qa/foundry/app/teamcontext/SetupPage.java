package io.github.qa.foundry.app.teamcontext;

import com.fasterxml.jackson.annotation.JsonUnwrapped;
import io.github.qa.foundry.application.teamcontext.query.SetupOverview;

/**
 * What the first launch shows (E5.6): the team space's setup and where the
 * Foundry GitHub App is installed from
 * ({@code foundry.github-app.install-url}), the link of « Install GitHub App »
 * for the delivery by pull requests.
 */
public record SetupPage(@JsonUnwrapped SetupOverview setup, String gitHubAppInstallation) {
}
