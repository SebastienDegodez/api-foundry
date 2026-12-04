package io.github.qa.foundry.app;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.runtime.Startup;
import java.lang.reflect.Method;
import java.util.Arrays;
import java.util.List;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The composition root builds each connector (GitHub, Azure DevOps, Microcks)
 * at start-up, not on its first call, so a bad configuration stops Foundry from
 * starting: see {@link GitHubStartupTest}, {@link AzureDevOpsStartupTest} and
 * {@link MicrocksStartupTest}.
 */
class ConnectorsStartupTest {
   @ParameterizedTest
   @ValueSource(strings = {"gitHubAccess", "azureDevOpsAccess", "microcksContracts"})
   void eachConnectorIsBuiltWhenFoundryStarts(String producer) {
      List<Method> producers = Arrays.stream(FoundryApp.class.getDeclaredMethods())
            .filter(method -> method.getName().equals(producer)).toList();

      assertFalse(producers.isEmpty());
      assertTrue(producers.stream().allMatch(method -> method.isAnnotationPresent(Startup.class)));
   }
}
