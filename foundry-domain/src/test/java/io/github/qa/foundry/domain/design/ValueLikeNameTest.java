package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * A name observed in traffic that reads as a value is never written (§11
 * Données).
 */
class ValueLikeNameTest {
   @ParameterizedTest
   @ValueSource(strings = {"lea.durand@example.com", "a@b.co", "123e4567-e89b-12d3-a456-426614174000",
         "123E4567-E89B-12D3-A456-426614174000", "2024-01-31", "2024-01-31T10:00:00Z", "1042", "C-1042", "2024",
         "INV-2024-001", "C-10421", "AKIAIOSFODNN7EXAMPLE", "ASIAIOSFODNN7EXAMPLE", "AIzaSyD-abcdefgh",
         "eyJhbGciOiJIUzI1NiJ9", "sk_live_abc", "SK_TEST_x", "rk_live_1", "pk_test_z", "ghp_abc", "github_pat_x",
         "xoxb-1", "9f86d081884c", "DEADBEEF0001", "x7Kq9mZp2Lw8Rt4Vn6Yb", "abcdef0a-bcde-fabc-defa-bcdefabcdefa",
         "2024-01-31-orders-archive", "aBcDeFgHiJkLmNoPq123", "a8f3k2l9q0w7e5r1", "k3j9x0q2m7a8z1w5t6y4"})
   void readsAsAValue(String name) {
      assertEquals(true, ValueLikeName.reads(name), name);
   }

   @ParameterizedTest
   @ValueSource(strings = {"customer", "email", "customerId", "address1", "sha256", "line_2", "v2", "@type", "a@b",
         "user@localhost", "AKIA", "AKIAshort", "eyJ", "deadbeefcafe", "abcdef01234", "abcd-01-31",
         "abcdefab-cdef-abcd-efab-cdefabcdefag", "abcdefabxcdef-abcd-efab-cdefabcdefab", "paymentMethodIdentifier1",
         "customerIdentifier2", "shippingAddressLine2", "createdAt", "x-request-id", "a1b2c", "a@.co", "@b.co",
         "abcdefab-cdefa-bcd-efab-cdefabcdefab", "2024x01-31-orders-archive", "202a-01-31-orders-archive",
         "2024-0a-31-orders-archive", "2024-01x31-orders-archive", "2024-01-3a-orders-archive", "AKIAABCDEFG",
         "AKIAABCDEFGH", "AKIAIOSFODNN7EXAMPLEX", "AKIAIOSFODNN7EXAMPLe", "x509", "p95", "24h", "e164", "h264", "v10",
         "fy2024", "abc1234", "iso3166Alpha2CountryCode", "007", "C-104", "aBcDeFgHiJkLmNoPqr12", "aBcDeFgHiJkLmNoPq12",
         "sha256withrsaencryption", "utf8mb4unicodeci1520", "a8f3k2l9q0w7e5r", "xyzab1234xyzab1234"})
   void readsAsAName(String name) {
      assertEquals(false, ValueLikeName.reads(name), name);
   }
}
