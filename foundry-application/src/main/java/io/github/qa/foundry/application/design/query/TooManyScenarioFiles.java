package io.github.qa.foundry.application.design.query;

/** Refusal of a generation sent more feature files than the bound allows. */
public final class TooManyScenarioFiles extends RuntimeException {
   private final int most;

   public TooManyScenarioFiles(int most) {
      super("TooManyScenarioFiles " + most);
      this.most = most;
   }

   public int most() {
      return most;
   }
}
