package io.github.qa.foundry.application.design.command;

/**
 * Whether a person asks the AI again for a generation (E1.7, 2nd sentence): the
 * AI outputs already written are taken again unless a person asks for new ones.
 */
public enum AiRegeneration {
   /** The outputs already written are taken again; only what changed is asked. */
   NOT_REQUESTED,
   /** Every gap is asked again and its answer replaces the written one. */
   REQUESTED
}
