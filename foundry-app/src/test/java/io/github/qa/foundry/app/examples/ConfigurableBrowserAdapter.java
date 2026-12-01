package io.github.qa.foundry.app.examples;

import com.microsoft.playwright.BrowserType;
import io.quarkiverse.playwright.PlaywrightAdapter;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Optional;

/**
 * Lets the browser journey run on a browser already installed on the machine,
 * where Playwright cannot download its own. The executable comes from the
 * system property {@code playwright.chromium.executable} or else the
 * environment variable {@code PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH}. When
 * neither is set, Playwright launches its own browser, found under
 * {@code PLAYWRIGHT_BROWSERS_PATH} or its default cache (CI installs it with
 * {@code com.microsoft.playwright.CLI install --with-deps chromium}).
 */
public class ConfigurableBrowserAdapter implements PlaywrightAdapter {
   static final String PROPERTY = "playwright.chromium.executable";
   static final String ENVIRONMENT = "PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH";

   @Override
   public BrowserType.LaunchOptions adaptLaunchOptions(BrowserType.LaunchOptions options) {
      executable().ifPresent(options::setExecutablePath);
      return options;
   }

   static Optional<Path> executable() {
      String configured = System.getProperty(PROPERTY, System.getenv(ENVIRONMENT));
      if (configured == null || configured.isBlank()) {
         return Optional.empty();
      }
      Path path = Path.of(configured);
      if (!Files.isExecutable(path)) {
         throw new IllegalStateException(PROPERTY + " / " + ENVIRONMENT + " names no executable browser: " + path);
      }
      return Optional.of(path);
   }
}
