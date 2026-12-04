package io.github.qa.foundry.infrastructure.persistence.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.time.ZoneId;
import java.time.ZoneOffset;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The previews of contracts from traffic are kept a short while, by team space
 * and digest, bounded per team space and in characters (§11 Isolation, §11
 * Innocuité).
 */
class InMemoryPreviewedTrafficContractsTest {
   private static final TeamSpaceId ORDERS = new TeamSpaceId("orders-team");
   private static final TeamSpaceId SHOP = new TeamSpaceId("shop-team");
   private static final Duration TIME = Duration.ofMinutes(15);

   private final MovingClock clock = new MovingClock();

   @Test
   void aPreviewIsKeptForItsTeamSpaceAndDigestOnly() {
      InMemoryPreviewedTrafficContracts previews = previews(10, 1_000);
      ConsolidatedContract contract = contract("orders-svc", "openapi: 3.1.0");

      previews.keep(ORDERS, "d1", contract);

      assertEquals(Optional.of(contract), previews.previewed(ORDERS, "d1"));
      assertEquals(Optional.empty(), previews.previewed(ORDERS, "d2"));
      assertEquals(Optional.empty(), previews.previewed(SHOP, "d1"));
   }

   @Test
   void aPreviewIsForgottenOnceItsTimeIsOver() {
      InMemoryPreviewedTrafficContracts previews = previews(10, 1_000);
      previews.keep(ORDERS, "d1", contract("orders-svc", "a"));

      clock.move(TIME.minusSeconds(1));
      assertEquals(true, previews.previewed(ORDERS, "d1").isPresent());
      clock.move(Duration.ofSeconds(1));
      assertEquals(Optional.empty(), previews.previewed(ORDERS, "d1"));
   }

   @Test
   void previewingAgainKeepsItLonger() {
      InMemoryPreviewedTrafficContracts previews = previews(10, 1_000);
      previews.keep(ORDERS, "d1", contract("orders-svc", "a"));
      clock.move(Duration.ofMinutes(10));
      previews.keep(ORDERS, "d1", contract("orders-svc", "a"));

      clock.move(Duration.ofMinutes(10));

      assertEquals(true, previews.previewed(ORDERS, "d1").isPresent());
   }

   @Test
   void aTeamSpaceKeepsItsLatestPreviewsTheOthersTheirs() {
      InMemoryPreviewedTrafficContracts previews = previews(2, 1_000);
      previews.keep(SHOP, "s1", contract("shop-svc", "s"));
      previews.keep(ORDERS, "d1", contract("orders-svc", "a"));
      previews.keep(ORDERS, "d2", contract("orders-svc", "b"));
      previews.keep(ORDERS, "d3", contract("orders-svc", "c"));

      assertEquals(Optional.empty(), previews.previewed(ORDERS, "d1"));
      assertEquals(true, previews.previewed(ORDERS, "d2").isPresent());
      assertEquals(true, previews.previewed(ORDERS, "d3").isPresent());
      assertEquals(true, previews.previewed(SHOP, "s1").isPresent());
   }

   @Test
   void theOldestPreviewsOfAllTeamSpacesAreForgottenPastTheCharactersTheLastKeptAlone() {
      InMemoryPreviewedTrafficContracts previews = previews(10, 10);
      previews.keep(SHOP, "s1", contract("shop-svc", "12345"));
      previews.keep(ORDERS, "d1", contract("orders-svc", "12345"));
      previews.keep(ORDERS, "d2", contract("orders-svc", "1"));

      assertEquals(Optional.empty(), previews.previewed(SHOP, "s1"));
      assertEquals(true, previews.previewed(ORDERS, "d1").isPresent());
      assertEquals(true, previews.previewed(ORDERS, "d2").isPresent());

      previews.keep(ORDERS, "d3", contract("orders-svc", "x".repeat(20)));

      assertEquals(Optional.empty(), previews.previewed(ORDERS, "d1"));
      assertEquals(Optional.empty(), previews.previewed(ORDERS, "d2"));
      assertEquals(true, previews.previewed(ORDERS, "d3").isPresent());
   }

   private InMemoryPreviewedTrafficContracts previews(int perTeam, long allCharacters) {
      return new InMemoryPreviewedTrafficContracts(clock, TIME, perTeam, allCharacters);
   }

   private static ConsolidatedContract contract(String flow, String document) {
      return new ConsolidatedContract(flow, List.of(), List.of(), List.of(), 0, List.of(), document);
   }

   /** A clock a test moves forward. */
   private static final class MovingClock extends Clock {
      private Instant now = Instant.parse("2026-12-04T09:00:00Z");

      void move(Duration by) {
         now = now.plus(by);
      }

      @Override
      public ZoneId getZone() {
         return ZoneOffset.UTC;
      }

      @Override
      public Clock withZone(ZoneId zone) {
         return this;
      }

      @Override
      public Instant instant() {
         return now;
      }
   }
}
