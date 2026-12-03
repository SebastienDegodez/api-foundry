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
 * that now requires a field breaks the clients that do not send it; a response
 * that may now answer a value or a status clients do not know is risky for
 * them.
 */
public enum FacetKind {
   OPERATION(new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(BREAKING, COMPATIBLE)), RESPONSE(
         new SignVerdicts(BREAKING, RISKY),
         new SignVerdicts(BREAKING, RISKY)), PARAMETER(new SignVerdicts(BREAKING, COMPATIBLE),
               new SignVerdicts(BREAKING, COMPATIBLE)), PROPERTY(new SignVerdicts(BREAKING, COMPATIBLE),
                     new SignVerdicts(BREAKING, COMPATIBLE)), REQUIRED(new SignVerdicts(COMPATIBLE, BREAKING),
                           new SignVerdicts(BREAKING, COMPATIBLE)), TYPE(new SignVerdicts(BREAKING, COMPATIBLE),
                                 new SignVerdicts(BREAKING, COMPATIBLE)), ENUM_VALUE(
                                       new SignVerdicts(BREAKING, COMPATIBLE), new SignVerdicts(BREAKING, RISKY));

   /** The kinds that hold the facts under their place. */
   private static final Set<FacetKind> HOLDERS = EnumSet.of(OPERATION, RESPONSE, PARAMETER, PROPERTY);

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
    * Whether a fact of this kind holds the facts under its place: an operation, a
    * response, a parameter or a property.
    */
   public boolean holds() {
      return HOLDERS.contains(this);
   }

   /** The kind as written: {@code enum-value}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
