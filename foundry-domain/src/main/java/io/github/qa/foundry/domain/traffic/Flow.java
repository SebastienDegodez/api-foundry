package io.github.qa.foundry.domain.traffic;

import java.util.Optional;

/**
 * The flow an exchange belongs to (E2.4): the service whose traffic it is, its
 * {@code service.name}, and the host it reached, its {@code server.address};
 * either may be unknown. An exchange without a service is unnamed: it belongs
 * to no flow.
 */
public record Flow(Optional<ServiceName> service, Optional<HostName> host) {
   static final int LONGEST_HOST = 253;

   /** The flow of an exchange no service named, on no known host. */
   public static Flow unnamed() {
      return new Flow(Optional.empty(), Optional.empty());
   }

   /**
    * The flow these observed texts name: a blank or too long service name, or
    * host, reads as unknown (§11 Données).
    */
   public static Flow observed(Optional<String> service, Optional<String> host) {
      return new Flow(service.flatMap(ServiceName::read), host.map(String::strip)
            .filter(name -> !name.isEmpty() && name.length() <= LONGEST_HOST).map(HostName::new));
   }
}
