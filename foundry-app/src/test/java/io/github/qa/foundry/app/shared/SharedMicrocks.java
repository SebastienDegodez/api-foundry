package io.github.qa.foundry.app.shared;

import io.github.microcks.testcontainers.MicrocksContainer;
import java.io.File;
import java.util.Map;
import java.util.function.Consumer;
import java.util.function.Supplier;
import org.testcontainers.DockerClientFactory;
import org.testcontainers.containers.output.OutputFrame;
import org.testcontainers.utility.DockerImageName;

/**
 * A Microcks container started once per test JVM ({@link SharedContainers}),
 * reached from any class loader by its HTTP endpoint and its container id: the
 * same calls as {@link MicrocksContainer}'s, through its static helpers.
 * Started lazily, never stopped between test classes; Ryuk removes it when the
 * JVM exits.
 */
public final class SharedMicrocks {
   /**
    * Microcks' JVM image, the only one whose JS dispatchers do not crash
    * (segmentation fault of the native image's JavaScript engine).
    */
   static final DockerImageName JVM_IMAGE = DockerImageName.parse("microcks/microcks-uber:1.16.0")
         .asCompatibleSubstituteFor("quay.io/microcks/microcks-uber");
   /** Microcks' native image: starts fast, small, for contracts without JS. */
   static final DockerImageName NATIVE_IMAGE = DockerImageName.parse("quay.io/microcks/microcks-uber:1.16.0-native");
   /**
    * The JVM image's options with a capped heap: the image's own
    * {@code MaxRAMPercentage=70} would let each Microcks take 70% of the machine.
    */
   private static final String JVM_OPTIONS = "-XX:AOTCache=/deployments/app.aot -Xms64m -Xmx512m"
         + " -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC";
   /**
    * Echoes to the test output what the JVM says of its AOT cache: an image whose
    * cache does not fit the runner's CPU warns there, and starts slower.
    */
   private static final Consumer<OutputFrame> AOT_LINES = frame -> {
      String line = frame.getUtf8String();
      if (line.contains("[aot") || line.contains("AOTCache") || line.contains("AOT cache")) {
         System.out.print("[shared microcks] " + line);
      }
   };
   private static final long NATIVE_MEMORY = 768L * 1024 * 1024;
   /**
    * The largest artifact Microcks takes: GitHub's official description is 11 MB,
    * above its default limit.
    */
   private static final String UPLOAD_LIMIT = "50MB";
   /**
    * The schedule of Microcks' importer refresh, switched off ({@code -}, Spring's
    * disabled cron): by default every two hours on the hour Microcks runs the
    * active importers the tests declare ({@code MicrocksImporters}), fetches their
    * URLs and rewrites the jobs Foundry reads the owner of each API from, so that
    * a test running at that moment saw every API common.
    */
   static final String IMPORTER_REFRESH = "SERVICES_UPDATE_INTERVAL";
   static final String NEVER = "-";

   private final String endpoint;
   private final String containerId;

   private SharedMicrocks(Map<String, String> facts) {
      this.endpoint = facts.get("endpoint");
      this.containerId = facts.get(SharedContainers.CONTAINER);
   }

   /** The Microcks named {@code name}, started by {@code container} once. */
   public static SharedMicrocks of(String name, Supplier<MicrocksContainer> container) {
      return new SharedMicrocks(SharedContainers.once("microcks." + name, () -> {
         MicrocksContainer microcks = container.get();
         microcks.start();
         return Map.of("endpoint", microcks.getHttpEndpoint(), SharedContainers.CONTAINER, microcks.getContainerId());
      }));
   }

   /** A Microcks on the JVM image, its heap capped. */
   public static MicrocksContainer jvm() {
      return new MicrocksContainer(JVM_IMAGE).withEnv("JDK_JAVA_OPTIONS", JVM_OPTIONS).withLogConsumer(AOT_LINES)
            .withEnv(IMPORTER_REFRESH, NEVER).withEnv("SPRING_SERVLET_MULTIPART_MAX_FILE_SIZE", UPLOAD_LIMIT)
            .withEnv("SPRING_SERVLET_MULTIPART_MAX_REQUEST_SIZE", UPLOAD_LIMIT);
   }

   /** A Microcks on the native image, its memory capped. */
   public static MicrocksContainer nativeImage() {
      return new MicrocksContainer(NATIVE_IMAGE).withEnv(IMPORTER_REFRESH, NEVER)
            .withCreateContainerCmdModifier(command -> command.getHostConfig().withMemory(NATIVE_MEMORY));
   }

   public String getHttpEndpoint() {
      return endpoint;
   }

   /**
    * The base URL of a REST mock, as {@link MicrocksContainer} names it (spaces
    * kept).
    */
   public String getRestMockEndpoint(String service, String version) {
      return endpoint + "/rest/" + service + "/" + version;
   }

   public void importAsMainArtifact(File artifact) throws Exception {
      MicrocksContainer.importArtifact(endpoint, artifact, true);
   }

   public void importAsSecondaryArtifact(File artifact) throws Exception {
      MicrocksContainer.importArtifact(endpoint, artifact, false);
   }

   public Long getServiceInvocationsCount(String service, String version) {
      return MicrocksContainer.getServiceInvocationsCount(endpoint, service, version);
   }

   /** Freezes the container: Microcks no longer answers. */
   public void pause() {
      DockerClientFactory.instance().client().pauseContainerCmd(containerId).exec();
   }

   /** Unfreezes the container after {@link #pause()}. */
   public void resume() {
      DockerClientFactory.instance().client().unpauseContainerCmd(containerId).exec();
   }
}
