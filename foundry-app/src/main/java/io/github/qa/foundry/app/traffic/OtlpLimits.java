package io.github.qa.foundry.app.traffic;

import io.smallrye.config.ConfigMapping;
import io.smallrye.config.WithDefault;

/**
 * The bounds of the OTLP receiver (E2.1, §11 Innocuité): its port and host, the
 * largest request it reads and how far a gzip request may inflate, and how many
 * exports it receives at once.
 */
@ConfigMapping(prefix = "foundry.otlp.http")
public interface OtlpLimits {
   @WithDefault("4318")
   int port();

   @WithDefault("0.0.0.0")
   String host();

   @WithDefault("4194304")
   int maxRequestSize();

   @WithDefault("16777216")
   int maxDecompressedSize();

   @WithDefault("8")
   int concurrentExports();
}
