package io.github.qa.foundry.domain.proposal;

/**
 * Why the schema of the contract refuses an edited value (E5.5), as a reason
 * code the entry point turns into a message. {@code ExternalReference}: the
 * contract refers to another document, never followed, so the value cannot be
 * checked and is refused rather than let through.
 */
public enum ConformanceReason {
   REQUIRED_FIELD("RequiredField"), EMPTY_VALUE("EmptyValue"), OUT_OF_ENUM("OutOfEnum"), WRONG_TYPE(
         "WrongType"), BELOW_MINIMUM("BelowMinimum"), ABOVE_MAXIMUM("AboveMaximum"), TOO_SHORT("TooShort"), TOO_LONG(
               "TooLong"), PATTERN_MISMATCH("PatternMismatch"), FORMAT_MISMATCH(
                     "FormatMismatch"), OUT_OF_CONTRACT("OutOfContract"), EXTERNAL_REFERENCE("ExternalReference");

   private final String code;

   ConformanceReason(String code) {
      this.code = code;
   }

   /** The reason code: {@code OutOfEnum}. */
   public String code() {
      return code;
   }
}
