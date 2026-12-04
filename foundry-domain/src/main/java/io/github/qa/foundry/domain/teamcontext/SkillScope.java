package io.github.qa.foundry.domain.teamcontext;

/**
 * Where a skill or an agent comes from (E4.1, PRD §3 « Entreprise »): the
 * company's folder, read by every team space, or the team space's own folder,
 * read by it alone (§11 Isolation).
 */
public enum SkillScope {
   COMPANY, TEAM
}
