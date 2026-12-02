package io.github.qa.foundry.app.integration;

import com.microsoft.playwright.BrowserType;
import io.github.qa.foundry.app.examples.ConfigurableBrowserAdapter;
import java.util.List;

/**
 * The browser of the integration journeys: the configured one, which resolves
 * {@code keycloak} to the Keycloak of {@link MicrocksHost}, as a person's
 * browser resolves the address of their company's Keycloak.
 */
public class HostBrowserAdapter extends ConfigurableBrowserAdapter {

   @Override
   public BrowserType.LaunchOptions adaptLaunchOptions(BrowserType.LaunchOptions options) {
      return super.adaptLaunchOptions(options).setArgs(List.of("--host-resolver-rules=" + MicrocksHost.keycloakRule()));
   }
}
