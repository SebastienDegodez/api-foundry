package io.github.qa.foundry.app.shared;

import com.github.dockerjava.api.exception.NotFoundException;
import org.testcontainers.DockerClientFactory;

import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;
import java.util.function.Supplier;

/**
 * What the test JVM has started once, whatever the class loader asking. Quarkus
 * loads each test class, and the test resources it declares, in a class loader
 * of its own: a {@code static} container field is a new container for every
 * test class, and the old ones run until the JVM exits. This registry lives in
 * the JVM's system properties instead, as plain strings (the coordinates of
 * what was started: endpoint, container id, port...), and starts each named
 * thing on the first call only, under a lock every class loader shares (an
 * interned string). The containers it starts are never stopped between test
 * classes: Testcontainers' Ryuk removes them when the JVM exits. A start that
 * names its container ({@value #CONTAINER}) is checked still running each time
 * it is asked for again.
 */
public final class SharedContainers {
   private static final String PREFIX = "foundry-tests.shared.";
   /**
    * The fact naming the id of the container a start launched, checked on reuse.
    */
   public static final String CONTAINER = "container";

   private SharedContainers() {
   }

   /**
    * The facts {@code start} returned the first time {@code name} was asked for in
    * this JVM; {@code start} runs on that first call only.
    */
   public static Map<String, String> once(String name, Supplier<Map<String, String>> start) {
      String key = PREFIX + name;
      synchronized (key.intern()) {
         String names = System.getProperty(key);
         if (names == null) {
            Map<String, String> facts = start.get();
            facts.forEach((fact, value) -> System.setProperty(key + "." + fact, value));
            names = String.join(",", facts.keySet());
            System.setProperty(key, names);
         }
         Map<String, String> facts = new LinkedHashMap<>();
         Arrays.stream(names.split(",")).filter(fact -> !fact.isEmpty())
               .forEach(fact -> facts.put(fact, System.getProperty(key + "." + fact)));
         Optional.ofNullable(facts.get(CONTAINER)).ifPresent(container -> requireRunning(name, container));
         return facts;
      }
   }

   /**
    * Fails at once when the container a test asks for again has stopped (killed
    * for memory, removed by hand): starting another would lose what was imported
    * into it once, so every later test would fail far from the cause. A paused
    * container is still running.
    */
   private static void requireRunning(String name, String container) {
      Boolean running;
      try {
         running = DockerClientFactory.instance().client().inspectContainerCmd(container).exec().getState()
               .getRunning();
      } catch (NotFoundException removed) {
         running = false;
      }
      if (!Boolean.TRUE.equals(running)) {
         throw new IllegalStateException("The shared container " + name + " (" + container
               + ") no longer runs: rerun the tests; check its memory limit and the Docker allowance.");
      }
   }

   /** Runs {@code action} the first time {@code name} is asked for in this JVM. */
   public static void once(String name, Runnable action) {
      once(name, () -> {
         action.run();
         return Map.of();
      });
   }
}
