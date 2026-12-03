package io.github.qa.foundry.domain.contract;

import java.util.regex.Pattern;

/**
 * One response an operation declares (E1.9): its status as written
 * ({@code 201}, {@code 4XX}, {@code default}) and what it says of its body.
 */
public record DeclaredResponse(String status, ResponseBody body) {
   private static final Pattern CLIENT_ERROR = Pattern.compile("4(XX|xx|\\d\\d)");

   public DeclaredResponse {
      if (status.isBlank()) {
         throw new IllegalArgumentException("A response needs a status");
      }
   }

   /**
    * Whether it answers this status ({@code 403}): written as is, or as its range
    * ({@code 4XX}, {@code 4xx}).
    */
   public boolean answers(String answered) {
      return status.equals(answered) || status.equalsIgnoreCase(answered.charAt(0) + "XX");
   }

   /**
    * A client error: {@code 4XX}, or {@code 400} to {@code 499}; never
    * {@code default}.
    */
   public boolean clientError() {
      return CLIENT_ERROR.matcher(status).matches();
   }
}
