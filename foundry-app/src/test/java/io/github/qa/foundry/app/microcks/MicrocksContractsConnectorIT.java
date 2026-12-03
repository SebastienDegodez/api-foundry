package io.github.qa.foundry.app.microcks;

import io.github.qa.foundry.application.design.port.ImportedApi;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.infrastructure.microcks.MicrocksRestContracts;
import io.github.qa.foundry.infrastructure.microcks.MicrocksServiceAccount;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.time.Duration;
import org.junit.jupiter.api.Test;

/**
 * Story #29 AC-03 (NFR-009): the Microcks connector is proven against a real
 * Microcks in a container, without any real account. API Pastry 2.0 is
 * imported, the connector lists it and reads its contract: the contract read is
 * the one imported, and Microcks holds exactly what it held before the reads.
 * Needs Docker (Testcontainers).
 */
class MicrocksContractsConnectorIT {
   private static final ApiIdentity PASTRY = ApiIdentity.of("API Pastry", "2.0");
   private static final Duration TIMEOUT = Duration.ofSeconds(2);
   private static final MicrocksServiceAccount READER = MicrocksServiceAccount.anonymous();

   // AC-03 — Le connecteur est prouvé contre un vrai Microcks
   @Test
   void theContractReadIsTheOneImportedAndNothingIsWrittenToMicrocks() throws IOException {
      SharedMicrocks microcks = ImportedContracts.microcks();
      URI url = URI.create(microcks.getHttpEndpoint());
      String servicesBefore = read(url, "/api/services?page=0&size=200");
      MicrocksRestContracts connector = new MicrocksRestContracts(url, TIMEOUT, READER);

      assertTrue(connector.importedApis().stream().map(ImportedApi::api).toList().contains(PASTRY),
            "Microcks offers API Pastry 2.0");
      ContractDocument contract = connector.contractOf(PASTRY).orElseThrow();

      assertEquals(Files.readString(ReferenceDatasets.path(ImportedContracts.PASTRY_CONTRACT), StandardCharsets.UTF_8),
            contract.content());
      assertEquals(servicesBefore, read(url, "/api/services?page=0&size=200"),
            "no API created, changed or deleted in Microcks");
   }

   // A Microcks that does not answer is reported unavailable
   @Test
   void aMicrocksThatDoesNotAnswerIsUnavailable() {
      MicrocksRestContracts connector = new MicrocksRestContracts(URI.create("http://localhost:1"), TIMEOUT, READER);

      assertThrows(MicrocksUnavailable.class, connector::importedApis);
      assertThrows(MicrocksUnavailable.class, () -> connector.contractOf(PASTRY));
   }

   private static String read(URI microcks, String path) {
      try {
         return HttpClient.newHttpClient()
               .send(HttpRequest.newBuilder(microcks.resolve(path)).GET().build(), HttpResponse.BodyHandlers.ofString())
               .body();
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      } catch (InterruptedException e) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(e);
      }
   }
}
