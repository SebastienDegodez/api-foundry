package io.github.qa.foundry.domain.contract;

import static io.github.qa.foundry.domain.contract.ChangeVerdict.BREAKING;
import static io.github.qa.foundry.domain.contract.ChangeVerdict.COMPATIBLE;
import static io.github.qa.foundry.domain.contract.ChangeVerdict.RISKY;

import java.util.EnumSet;
import java.util.Locale;
import java.util.Set;

/**
 * What a fact of a contract's shape says, and the table of
 * {@code diff.classifier
 * v1} (E1.14, PRD §8): the verdict of the fact removed and added, in a request
 * and in a response. Removing what a consumer relies on breaks it; a request
 * that now requires a field, or constrains a value it left free (a type, an
 * enumeration), or narrows the types it accepts, breaks the clients that do not
 * send it; a response that may now answer a value, a type, a null, an
 * alternative, a shape once unresolved or a status clients do not know is risky
 * for them.
 */
public enum FacetKind {
   OPERATION(new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(BREAKING, COMPATIBLE)), RESPONSE(
         new SignVerdicts(BREAKING, RISKY), new SignVerdicts(BREAKING, RISKY)), PARAMETER(
               new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(BREAKING, COMPATIBLE)),
   /** A request or response body, declared at all. */
   BODY(new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(BREAKING, COMPATIBLE)), PROPERTY(
         new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(BREAKING, COMPATIBLE)), REQUIRED(
               new SignVerdicts(COMPATIBLE, BREAKING), new SignVerdicts(BREAKING, COMPATIBLE)),
   /**
    * A type the value may have: in a request, one more widens what is accepted,
    * one less narrows it.
    */
   TYPE(new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(BREAKING, RISKY)),
   /**
    * A type constrains the value at all: in a request, a type where there was none
    * constrains a free value, no type at all relaxes it.
    */
   TYPED(new SignVerdicts(COMPATIBLE, BREAKING), new SignVerdicts(BREAKING, RISKY)), NULLABLE(
         new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(COMPATIBLE, RISKY)), ENUMERATION(
               new SignVerdicts(COMPATIBLE, BREAKING), new SignVerdicts(RISKY, COMPATIBLE)), ENUM_VALUE(
                     new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(BREAKING, RISKY)), ALTERNATIVE(
                           new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(COMPATIBLE, RISKY)),
   /**
    * A local reference that names nothing: resolving it gives the place a shape
    * its consumers never saw, risky for them; breaking one breaks the contract.
    */
   UNRESOLVED(new SignVerdicts(RISKY, BREAKING), new SignVerdicts(RISKY, BREAKING)),
   /**
    * The schema a place references, by name: never compared itself (a schema
    * renamed is the same shape), it names the alternative a schema referenced
    * alone stands for beside a {@code oneOf} or an {@code anyOf}.
    */
   NAMED(new SignVerdicts(COMPATIBLE, COMPATIBLE), new SignVerdicts(COMPATIBLE, COMPATIBLE));

   /**
    * The kinds a place holds for its owner (the operation, the response, the
    * parameter, the body, the property and whether it is required), not for the
    * schema at that place.
    */
   private static final Set<FacetKind> OWNED = EnumSet.of(OPERATION, RESPONSE, PARAMETER, BODY, PROPERTY, REQUIRED,
         ALTERNATIVE);

   /** The kinds that hold every fact under their place. */
   private static final Set<FacetKind> HOLDERS = EnumSet.of(OPERATION, RESPONSE, PARAMETER, BODY, PROPERTY,
         ALTERNATIVE);

   private final SignVerdicts request;
   private final SignVerdicts response;

   FacetKind(SignVerdicts request, SignVerdicts response) {
      this.request = request;
      this.response = response;
   }

   public ChangeVerdict verdict(MessageFlow flow, ChangeSign sign) {
      if (flow == MessageFlow.REQUEST) {
         return request.of(sign);
      }
      return response.of(sign);
   }

   /**
    * Whether a fact of this kind holds a fact of the other kind under its place:
    * an operation, a response, a parameter, a body, a property or an alternative
    * holds every fact under it; an enumeration holds its values, a type the fact
    * that the value is typed at all, an unresolved reference the shape it gives.
    */
   public boolean holds(FacetKind other) {
      return HOLDERS.contains(this) || this == ENUMERATION && other == ENUM_VALUE || this == TYPE && other == TYPED
            || this == UNRESOLVED;
   }

   /**
    * Whether a fact of this kind holds a fact of the other kind at its very place:
    * an unresolved reference holds the shape it gives, never the property, the
    * parameter, the body, the alternative or the other reference at its place,
    * which hold it: no two changes ever hold each other.
    */
   public boolean holdsAtItsPlace(FacetKind other) {
      return this != UNRESOLVED || !HOLDERS.contains(other) && other != UNRESOLVED;
   }

   /**
    * Whether a fact of this kind holds the other one whatever its sign: the shape
    * an unresolved reference gives once resolved is added as the reference is
    * removed.
    */
   public boolean holdsEitherSign() {
      return this == UNRESOLVED;
   }

   /** Whether a change of a fact of this kind is classified: a name is not. */
   public boolean compared() {
      return this != NAMED;
   }

   /** Whether a fact of this kind at a place says what the schema there is. */
   public boolean ofTheSchema() {
      return !OWNED.contains(this);
   }

   /**
    * Whether the verdict of a fact of the other kind, held at the same place,
    * decides the verdict of this one: whether a type is the first or the last at
    * its place.
    */
   public boolean decidedBy(FacetKind other) {
      return this == TYPE && other == TYPED;
   }

   /** The kind as written: {@code enum-value}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
