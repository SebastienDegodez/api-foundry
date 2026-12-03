package io.github.qa.foundry.domain.contract;

/**
 * A response a correction adds to an operation (E1.9): its status and its
 * description, {@code 400} « Bad request ».
 */
public record AddedResponse(String status, String description) {
   /** The client error response an operation without any gains. */
   public static final AddedResponse BAD_REQUEST = new AddedResponse("400", "Bad request");

   public AddedResponse {
      if (status.isBlank() || description.isBlank()) {
         throw new IllegalArgumentException("A response has a status and a description");
      }
   }
}
