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
import java.util.List;
import java.util.Set;
import java.util.HashSet;
import org.junit.jupiter.api.Test;

/**
 * The repositories that decide the owner of an API (API ownership rule), read
 * by the Microcks connector from a real Microcks in a container of its own.
 * Shop API 1.0 has three active main-artifact importers (shop/shop-api and, in
 * another case, Partners/Shop-API on GitHub; Contoso/Shop/Shop-API on Azure
 * DevOps, through its REST API), an inactive one (other/shop-api) and an active
 * importer of a secondary artifact (extras/shop-api): the three active
 * main-artifact importers all count, each on its forge, the others do not.
 * Order API 1.3 has only a switched-off importer (payments/order-api): its
 * refresh stopped, it still names the repository, so the API keeps its owner
 * instead of becoming common. Importers are created through
 * {@code POST /api/jobs}, so Microcks never fetches their URL. Needs Docker
 * (Testcontainers).
 */
class MicrocksImportersConnectorIT {
   private static final ApiIdentity SHOP = ApiIdentity.of("Shop API", "1.0");
   private static final ApiIdentity ORDER = ApiIdentity.of("Order API", "1.3");

   @Test
   void theActiveMainArtifactImportersNameTheRepositoriesOfEachForgeAndASwitchedOffOneStillDoesAlone()
         throws Exception {
      SharedMicrocks microcks = SharedMicrocks.of("importers", SharedMicrocks::nativeImage);
      microcks.importAsMainArtifact(
            ReferenceDatasets.path("reference/shop-api-1.0-ownership/shop-api-1.0.yaml").toFile());
      microcks.importAsMainArtifact(ReferenceDatasets.path("reference/order-api-1.3-audit/order-api.yaml").toFile());
      String url = microcks.getHttpEndpoint();
      MicrocksImporters.declare(url, "https://raw.githubusercontent.com/shop/shop-api/main/shop-api-1.0.yaml",
            "Shop API", "1.0", ACTIVE_MAIN);
      MicrocksImporters.declare(url, "https://github.com/Partners/Shop-API/raw/main/shop-api-1.0.yaml", "Shop API",
            "1.0", ACTIVE_MAIN);
      MicrocksImporters.declare(url,
            "https://dev.azure.com/Contoso/Shop/_apis/git/repositories/Shop-API/items?path=/shop-api-1.0.yaml"
                  + "&versionDescriptor.version=main&api-version=7.1",
            "Shop API", "1.0", ACTIVE_MAIN);
      MicrocksImporters.declare(url, "https://github.com/other/shop-api/raw/main/shop-api-1.0.yaml", "Shop API", "1.0",
            INACTIVE_MAIN);
      MicrocksImporters.declare(url, "https://github.com/extras/shop-api/raw/main/shop-api-metadata.yaml", "Shop API",
            "1.0", ACTIVE_SECONDARY);
      MicrocksImporters.declare(url, "https://raw.githubusercontent.com/payments/order-api/main/order-api.yaml",
            "Order API", "1.3", INACTIVE_MAIN);

      List<ImportedApi> imported = new MicrocksRestContracts(URI.create(url), Duration.ofSeconds(5),
            MicrocksServiceAccount.anonymous()).importedApis();
      ImportedApi shop = imported.stream().filter(api -> api.api().equals(SHOP)).findFirst().orElseThrow();
      ImportedApi order = imported.stream().filter(api -> api.api().equals(ORDER)).findFirst().orElseThrow();

      assertEquals(Set.of(new RepositoryName(Forge.GITHUB, "shop/shop-api"),
            new RepositoryName(Forge.GITHUB, "partners/shop-api"),
            new RepositoryName(Forge.AZURE_DEVOPS, "Contoso/Shop/Shop-API")), new HashSet<>(shop.repositories()));
      assertEquals(3, shop.repositories().size());
      assertEquals(List.of(new RepositoryName(Forge.GITHUB, "payments/order-api")), order.repositories());
   }
}
