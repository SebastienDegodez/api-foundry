package io.github.qa.foundry.domain.contract;

import java.util.List;

/** The responses one operation declares, in contract order (E1.9). */
public record DeclaredResponses(List<DeclaredResponse> values) {
   public DeclaredResponses {
      values = List.copyOf(values);
   }

   /** Whether one of them is a client error response. */
   public boolean declareClientError() {
      return values.stream().anyMatch(DeclaredResponse::clientError);
   }

   /** Whether some of them have a body and none of those bodies an example. */
   public boolean lackExamples() {
      return values.stream().anyMatch(response -> response.body() != ResponseBody.NONE)
            && values.stream().noneMatch(response -> response.body() == ResponseBody.WITH_EXAMPLE);
   }
}
