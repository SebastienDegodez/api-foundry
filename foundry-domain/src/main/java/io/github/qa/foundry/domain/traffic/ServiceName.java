package io.github.qa.foundry.domain.traffic;

import java.util.Optional;

/**
 * The name a Collector gives the service whose traffic it exports, its
 * {@code service.name} (E2.4): the name of a flow, as observed. Untrusted text
 * (§11 Données): a name blank or longer than {@value #LONGEST} characters reads
 * as absent, never cut.
 */
public record ServiceName(String value) {
   static final int LONGEST = 255;

   public ServiceName {
      value = value.strip();
      if (value.isEmpty() || value.length() > LONGEST) {
         throw new IllegalArgumentException("A service name holds 1 to " + LONGEST + " characters");
      }
   }

   /** The service name of that text, none when it is blank or too long. */
   public static Optional<ServiceName> read(String text) {
      return Optional.of(text.strip()).filter(name -> !name.isEmpty() && name.length() <= LONGEST)
            .map(ServiceName::new);
   }
}
