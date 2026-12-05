package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.HexFormat;
import java.util.List;
import java.util.Objects;
import java.util.regex.Pattern;
import java.util.stream.Collectors;

/**
 * What the AI is asked about one operation (E1.7): the operation, and the
 * SHA-256 of its gaps as they are asked, each one's path, name and schema
 * ({@link SchemaSpec#description()}), in the order the design meets them, and
 * what it is asked with ({@link AskedWith}: the model and the skills sent). The
 * same contract, model and skills give the same print; a change of the
 * operation that changes what the AI would be asked about it, another model or
 * a changed skill changes its print.
 */
public record OperationPrint(OperationKey operation, String digest) {
   private static final Pattern SHA_256 = Pattern.compile("[0-9a-f]{64}");

   public OperationPrint {
      Objects.requireNonNull(operation, "operation");
      if (digest == null || !SHA_256.matcher(digest).matches()) {
         throw new IllegalArgumentException("An operation print is a SHA-256 in lower-case hexadecimal");
      }
   }

   /**
    * The print of this operation, from the gaps of the design that are its own and
    * what the AI is asked with.
    */
   static OperationPrint of(OperationKey operation, List<ValueField> gaps, AskedWith askedWith) {
      String asked = gaps.stream().filter(gap -> gap.operation().equals(operation))
            .map(gap -> gap.path().text() + '\u0000' + gap.name() + '\u0000' + gap.schema().description())
            .collect(Collectors.joining("\n"));
      return new OperationPrint(operation, sha256(askedWith.text() + '\u0001' + operation.value() + '\n' + asked));
   }

   private static String sha256(String text) {
      try {
         return HexFormat.of()
               .formatHex(MessageDigest.getInstance("SHA-256").digest(text.getBytes(StandardCharsets.UTF_8)));
      } catch (NoSuchAlgorithmException e) {
         throw new IllegalStateException("SHA-256 is part of every Java runtime", e);
      }
   }
}
