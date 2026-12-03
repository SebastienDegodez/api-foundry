package io.github.qa.foundry.app.traffic;

import io.smallrye.config.ConfigMapping;
import io.smallrye.config.WithDefault;

/**
 * The bounds of the OTLP receiver (E2.1, §11 Innocuité), sized for the chart's
 * 512 MiB pod (a heap of 384 MiB): its port and host; the largest request it
 * reads ({@code max-request-size}, a declared {@code Content-Length}) and how
 * far one gzip request may inflate ({@code max-decompressed-size}, and no more
 * than {@code max-inflation-ratio} times its size, at least 1 MiB); how many
 * exports it reads at once and the bytes they may hold together
 * ({@code in-flight-budget}, request and inflated bytes reserved before a byte
 * is read; parsed as it is read, an export keeps only its spans, about six
 * times its bytes beyond their text at worst: {@code OtlpProtobufTraces}), one
 * team space holding at most half of each; how long a request's headers, then
 * its body, may take to arrive ({@code read-timeout}); how many connections it
 * keeps open, and from one remote address
 * ({@code max-connections-per-address}).
 */
@ConfigMapping(prefix = "foundry.otlp.http")
public interface OtlpLimits {
   @WithDefault("4318")
   int port();

   @WithDefault("0.0.0.0")
   String host();

   @WithDefault("4194304")
   int maxRequestSize();

   @WithDefault("8388608")
   int maxDecompressedSize();

   @WithDefault("32")
   int maxInflationRatio();

   @WithDefault("8")
   int concurrentExports();

   @WithDefault("16777216")
   long inFlightBudget();

   @WithDefault("10")
   int readTimeoutSeconds();

   @WithDefault("1024")
   int maxConnections();

   @WithDefault("32")
   int maxConnectionsPerAddress();
}
