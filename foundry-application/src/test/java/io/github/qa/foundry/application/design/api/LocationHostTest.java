package io.github.qa.foundry.application.design.api;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.Optional;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * A {@code Location} links two operations of the contract only when it names a
 * resource of the host the exchange reached (E3.4): a path, or an absolute URL
 * on that host.
 */
class LocationHostTest {
   @ParameterizedTest
   @CsvSource(delimiter = '|', nullValues = "none", value = {"/orders/A|none|true", " /orders/A |api.shop.test|true",
         "//evil.test/orders/A|api.shop.test|false", "https://api.shop.test/orders/A|api.shop.test|true",
         "https://API.shop.test:8443/orders/A|api.shop.test:8443|true", "https://api.shop.test/orders/A|none|false",
         "https://other.test/orders/A|api.shop.test|false", "orders/A|api.shop.test|false",
         "https://api.shop.test /x|api.shop.test|false", "urn:orders:A|api.shop.test|false",
         "//api.shop.test/orders/A|api.shop.test|true", "//api.shop.test:8443/orders/A|api.shop.test:8443|true",
         "//evil.test/orders/A|none|false", "http://[::1]:8080/orders/A|[::1]:8080|true",
         "http://[::1]/orders/A|[::2]|false", "http://[::1]/orders/A|::1|false"})
   void aLocationNamesAResourceOfTheHostTheExchangeReached(String location, String host, boolean own) {
      assertEquals(own, WorkflowLinkSources.onItsHost(location, Optional.ofNullable(host)));
   }
}
