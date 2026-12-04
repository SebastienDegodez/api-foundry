package io.github.qa.foundry.domain.design;

/**
 * An output of an earlier step, as a link of its success response gives it:
 * named after the link's parameter ({@code orderId}), its runtime expression
 * the link's ({@code $response.body#/id}), and where the link comes from
 * (E3.4).
 */
public record LinkedOutput(OutputSource source, LinkParameter link) {
   /** The step that gives it. */
   public StepId producer() {
      return source.step();
   }

   public LinkSource origin() {
      return source.origin();
   }

   /** The link's parameter name without its location ({@code path.orderId}). */
   public String name() {
      return link.name().substring(link.name().indexOf('.') + 1);
   }

   public String expression() {
      return link.expression();
   }
}
