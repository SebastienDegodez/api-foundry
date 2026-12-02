package io.github.qa.foundry.architecture.fixture;

import java.util.ServiceLoader;

/**
 * Counter-example of the ServiceLoader rule: a class outside
 * {@code infrastructure.plugin} that discovers services itself.
 */
public final class ServiceLoaderOutsidePlugin {
   private ServiceLoaderOutsidePlugin() {
   }

   public static long declared() {
      return ServiceLoader.load(Runnable.class).stream().count();
   }
}
