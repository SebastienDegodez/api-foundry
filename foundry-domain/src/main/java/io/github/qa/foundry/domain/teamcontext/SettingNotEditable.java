package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a setting of {@code config.yaml} that cannot be changed line by
 * line (§10, E5.3): its block is written inline ({@code traffic: {…}}). Names
 * the setting; the team changes it in its folder.
 */
public final class SettingNotEditable extends RuntimeException {
   private final String setting;

   public SettingNotEditable(String setting) {
      super("SettingNotEditable");
      this.setting = setting;
   }

   /** The setting, its block and key ({@code traffic.retentionDays}). */
   public String setting() {
      return setting;
   }
}
