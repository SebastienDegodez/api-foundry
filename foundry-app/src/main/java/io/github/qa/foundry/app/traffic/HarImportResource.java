package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.application.traffic.command.HarCarriesCredentials;
import io.github.qa.foundry.application.traffic.command.ImportHarFile;
import io.github.qa.foundry.application.traffic.command.ImportHarFileHandler;
import io.github.qa.foundry.application.traffic.port.ContractSourcesUnreachable;
import io.github.qa.foundry.application.traffic.port.RecordingFieldRepeated;
import io.github.qa.foundry.application.traffic.port.RecordingNotReadable;
import io.github.qa.foundry.application.traffic.port.RecordingTooLarge;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.io.IOException;
import java.io.InputStream;
import java.util.concurrent.Semaphore;
import java.util.stream.Collectors;
import java.util.stream.Stream;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The HAR import of the caller's team space (E2.17; zone 3 of the Sources
 * screen): the file posted as the request body, read up to its bound, inflated
 * within its bounds when it starts with the gzip signature (the OTLP receiver's
 * bounded stream), at most {@code concurrent-imports} at once, then
 * {@code ImportHarFile}. Every refusal answers its reason and a message in the
 * person's language, never the file's content, and never a 500 (§11 Innocuité,
 * §11 Données).
 */
@Path("/api/traffic/har")
@Produces(MediaType.APPLICATION_JSON)
public class HarImportResource {
   private static final int LEAST_INFLATION = 1 << 20;
   private static final int MEBIBYTE = 1 << 20;

   private final ImportHarFileHandler importHarFile;
   private final CallerTeamSpace caller;
   private final HarLimits limits;
   private final Semaphore imports;

   public HarImportResource(ImportHarFileHandler importHarFile, CallerTeamSpace caller, HarLimits limits) {
      this.importHarFile = importHarFile;
      this.caller = caller;
      this.limits = limits;
      this.imports = new Semaphore(limits.concurrentImports());
   }

   @POST
   @Consumes(MediaType.WILDCARD)
   public HarImportView importFile(InputStream body) throws IOException {
      if (!imports.tryAcquire()) {
         throw new HarImportsBusy();
      }
      try {
         byte[] file = body == null ? new byte[0] : body.readNBytes(limits.maxFileSize() + 1);
         if (file.length == 0) {
            throw new HarFileMissing();
         }
         if (file.length > limits.maxFileSize()) {
            throw new PayloadTooLarge();
         }
         InputStream content = OtlpRequest.payload(file, gzip(file), inflationLimit(file.length));
         return HarImportView.of(importHarFile.handle(new ImportHarFile(caller.teamSpaceId(), content)));
      } finally {
         imports.release();
      }
   }

   private long inflationLimit(int length) {
      return Math.min(limits.maxInflatedSize(), Math.max(LEAST_INFLATION, (long) length * limits.maxInflationRatio()));
   }

   private static boolean gzip(byte[] file) {
      return file.length > 1 && (file[0] & 0xff) == 0x1f && (file[1] & 0xff) == 0x8b;
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> carriesCredentials(HarCarriesCredentials refusal, HttpHeaders headers) {
      Language language = Messages.of(headers);
      String credentials = Stream
            .concat(refusal.headers().stream().map(name -> Messages.text(language, "HarCredential.header", name)),
                  refusal.queryParameters().stream()
                        .map(name -> Messages.text(language, "HarCredential.queryParameter", name)))
            .collect(Collectors.joining(", "));
      return answer(422, Messages.refusal(headers, "HarCarriesCredentials", credentials));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> notReadable(RecordingNotReadable refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "HarNotReadable"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> fieldRepeated(RecordingFieldRepeated refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "HarFieldRepeated", refusal.field()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> brokenStream(IOException refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "HarNotReadable"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> missing(HarFileMissing refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "HarFileMissing"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> tooManyEntries(RecordingTooLarge refusal, HttpHeaders headers) {
      String reason = switch (refusal.bound()) {
         case ENTRIES -> "HarTooManyEntries";
         case VALUE_CHARACTERS -> "HarValueTooLong";
         case TOKENS -> "HarTooManyTokens";
      };
      return answer(413, Messages.refusal(headers, reason, String.valueOf(refusal.limit())));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> tooLarge(PayloadTooLarge refusal, HttpHeaders headers) {
      return answer(413, Messages.refusal(headers, "HarTooLarge", String.valueOf(limits.maxFileSize() / MEBIBYTE),
            String.valueOf(limits.maxInflatedSize() / MEBIBYTE)));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> sourcesUnreachable(ContractSourcesUnreachable refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(503).header("Retry-After", "30")
            .entity(Messages.refusal(headers, "HarContractSourcesUnreachable", String.join(", ", refusal.sources())))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> busy(HarImportsBusy refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(429).header("Retry-After", "1")
            .entity(Messages.refusal(headers, "HarImportsBusy")).type(MediaType.APPLICATION_JSON_TYPE).build();
   }

   private static RestResponse<Refusal> answer(int status, Refusal refusal) {
      return RestResponse.ResponseBuilder.<Refusal>create(status).entity(refusal).type(MediaType.APPLICATION_JSON_TYPE)
            .build();
   }

   /** No file in the request. */
   static final class HarFileMissing extends RuntimeException {
      HarFileMissing() {
         super("No HAR file", null, false, false);
      }
   }

   /** More imports at once than the replica runs. */
   static final class HarImportsBusy extends RuntimeException {
      HarImportsBusy() {
         super("Too many HAR imports at once", null, false, false);
      }
   }
}
