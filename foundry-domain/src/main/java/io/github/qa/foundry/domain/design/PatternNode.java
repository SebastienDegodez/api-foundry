package io.github.qa.foundry.domain.design;

/** A part of a pattern, writing a text it matches. */
interface PatternNode {
   void write(StringBuilder text);
}
