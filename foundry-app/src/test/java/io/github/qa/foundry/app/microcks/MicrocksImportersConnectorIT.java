package io.github.qa.foundry.app.microcks;

import static io.github.qa.foundry.app.shared.MicrocksImporters.Importer.ACTIVE_MAIN;
import static io.github.qa.foundry.app.shared.MicrocksImporters.Importer.ACTIVE_SECONDARY;
import static io.github.qa.foundry.app.shared.MicrocksImporters.Importer.INACTIVE_MAIN;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksImporters;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.infrastructure.microcks.MicrocksRestContracts;
import io.github.qa.foundry.infrastructure.microcks.MicrocksServiceAccount;
import java.net.URI;
import java.time.Duration;
import java.util.Set;
import java.util.HashSet;
import org.junit.jupiter.api.Test;

/**
 * The repositories that decide the owner of an API (API ownership rule), read
 * by the Microcks connector from a real Microcks in a container of its own:
 * Shop API 1.0 has two active main-artifact importers (shop/shop-api and, in
 * another case, Partners/Shop-API), an inactive one (other/shop-api) and an
 * active importer of a secondary artifact (extras/shop-api). The two active
 * main-artifact importers both count; the others never do. Importers are
 * created through {@code POST /api/jobs}, so Microcks never fetches their URL.
 * Needs Docker (Testcontainers).
 */
class MicrocksImportersConnectorIT {
   private static final ApiIdentity SHOP = ApiIdentity.of("Shop API", "1.0");

   @Test
   void everyActiveMainArtifactImporterNamesARepositoryOfTheApiAndNoOtherImporterDoes() throws Exception {
      SharedMicrocks microcks = SharedMicrocks.of("importers", SharedMicrocks::nativeImage);
      microcks.importAsMainArtifact(
            ReferenceDatasets.path("reference/shop-api-1.0-ownership/shop-api-1.0.yaml").toFile());
      String url = microcks.getHttpEndpoint();
      MicrocksImporters.declare(url, "https://raw.githubusercontent.com/shop/shop-api/main/shop-api-1.0.yaml",
            "Shop API", "1.0", ACTIVE_MAIN);
      MicrocksImporters.declare(url, "https://github.com/Partners/Shop-API/raw/main/shop-api-1.0.yaml", "Shop API",
            "1.0", ACTIVE_MAIN);
      MicrocksImporters.declare(url, "https://github.com/other/shop-api/raw/main/shop-api-1.0.yaml", "Shop API", "1.0",
            INACTIVE_MAIN);
      MicrocksImporters.declare(url, "https://github.com/extras/shop-api/raw/main/shop-api-metadata.yaml", "Shop API",
            "1.0", ACTIVE_SECONDARY);

      ImportedApi shop = new MicrocksRestContracts(URI.create(url), Duration.ofSeconds(5),
            MicrocksServiceAccount.anonymous()).importedApis().stream().filter(api -> api.api().equals(SHOP))
            .findFirst().orElseThrow();

      assertEquals(Set.of(new RepositoryName(Forge.GITHUB, "shop/shop-api"),
            new RepositoryName(Forge.GITHUB, "partners/shop-api")), new HashSet<>(shop.repositories()));
      assertEquals(2, shop.repositories().size());
   }
}
