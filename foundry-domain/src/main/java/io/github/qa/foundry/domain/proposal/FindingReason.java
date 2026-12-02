package io.github.qa.foundry.domain.proposal;

/**
 * Why a check reports a file, as a reason code the entry point turns into a
 * message; every reason fails its check but {@code AiFile} and
 * {@code SecretSuspected}, flags a person looks at (E1.10, E4.4).
 */
public enum FindingReason {
   OPENAPI_INVALID("OpenApiInvalid", true), CONTRACT_MISSING("ContractMissing", true), UNKNOWN_PROPERTY(
         "UnknownProperty",
         true), SCHEMA_VIOLATION("SchemaViolation", true), UNKNOWN_OPERATION("UnknownOperation", true), SECRET_FOUND(
               "SecretFound", true), AI_MENTION_MISSING("AiMentionMissing", true), UNRECOGNISED_FILE("UnrecognisedFile",
                     true), AI_FILE("AiFile", false), SECRET_SUSPECTED("SecretSuspected", false);

   private final String code;
   private final boolean failing;

   FindingReason(String code, boolean failing) {
      this.code = code;
      this.failing = failing;
   }

   /** The reason code: {@code UnknownProperty}. */
   public String code() {
      return code;
   }

   /** Whether the finding fails its check, rather than only flagging it. */
   public boolean fails() {
      return failing;
   }
}
