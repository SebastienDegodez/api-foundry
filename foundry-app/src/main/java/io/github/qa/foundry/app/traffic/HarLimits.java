package io.github.qa.foundry.app.traffic;

import io.smallrye.config.ConfigMapping;
import io.smallrye.config.WithDefault;

/**
 * The bounds of the HAR import (E2.17, §11 Innocuité), sized for the chart's
 * 512 MiB pod: the largest file it reads ({@code max-file-size}, under the 10
 * MiB Quarkus accepts in a request), how far a gzip file may inflate
 * ({@code max-inflated-size}, and no more than {@code max-inflation-ratio}
 * times its size, at least 1 MiB), how many entries it reads, how long one body
 * may be, and how many imports run at once on a replica.
 */
@ConfigMapping(prefix = "foundry.har")
public interface HarLimits {
   @WithDefault("8388608")
   int maxFileSize();

   @WithDefault("33554432")
   int maxInflatedSize();

   @WithDefault("32")
   int maxInflationRatio();

   @WithDefault("2000")
   int maxEntries();

   @WithDefault("262144")
   int maxBodyCharacters();

   @WithDefault("2")
   int concurrentImports();
}
