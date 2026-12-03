package io.github.qa.foundry.app.traffic;

import java.util.HashMap;
import java.util.Map;

/**
 * The connections the OTLP receiver keeps open (E2.1, §11 Innocuité): at most
 * so many in all, and so many from one remote address, so that no client alone,
 * nor two, keeps the others' Collectors out.
 */
final class ConnectionCount {
   private final int most;
   private final int mostFromOneAddress;
   private final Map<String, Integer> fromAddress = new HashMap<>();
   private int open;

   ConnectionCount(int most, int mostFromOneAddress) {
      this.most = most;
      this.mostFromOneAddress = mostFromOneAddress;
   }

   /** Counts a connection from this address, if it fits. */
   synchronized boolean admitted(String address) {
      int fromIt = fromAddress.getOrDefault(address, 0);
      if (open >= most || fromIt >= mostFromOneAddress) {
         return false;
      }
      fromAddress.put(address, fromIt + 1);
      open++;
      return true;
   }

   /** No longer counts a connection from this address. */
   synchronized void released(String address) {
      fromAddress.computeIfPresent(address, (same, count) -> count == 1 ? null : count - 1);
      open--;
   }

   synchronized int open() {
      return open;
   }

   synchronized int openFrom(String address) {
      return fromAddress.getOrDefault(address, 0);
   }
}
