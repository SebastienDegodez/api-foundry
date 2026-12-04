package io.github.qa.foundry.domain.teamcontext;

import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.regex.Pattern;

/**
 * The field a team learns a value for (E4.2): {@code customer.id}. Learned from
 * a corrected path without its place in the example ({@code request.body.},
 * {@code response.body.}, {@code request.parameters.}) nor its array indexes,
 * so that {@code response.body[0].customer.id} teaches {@code customer.id}. At
 * most {@value #LONGEST} characters, segments of letters, digits, {@code _} and
 * {@code -} separated by {@code .}: any other name is no field of the memory,
 * so an untrusted name is never learned nor found.
 */
public record MemoryField(String name) {
   static final int LONGEST = 128;
   private static final Pattern SHAPE = Pattern.compile("[A-Za-z0-9_-]+(?:\\.[A-Za-z0-9_-]+)*");
   private static final Pattern INDEXES = Pattern.compile("\\[\\d+]");
   private static final List<String> PLACES = List.of("request.parameters.", "request.body.", "response.body.");
   private static final Pattern CREDENTIAL = Pattern
         .compile(".*(?:password|passwd|passphrase|secret|token|apikey|authorization|credential).*|pin|cvv|cvc");

   public MemoryField {
      if (!fits(name)) {
         throw new IllegalArgumentException("A memory field is a dotted name of at most " + LONGEST + " characters");
      }
   }

   /** The field of this name; none for a name out of shape or bounds. */
   public static Optional<MemoryField> named(String name) {
      return Optional.ofNullable(name).filter(MemoryField::fits).map(MemoryField::new);
   }

   /**
    * The field a correction at this path teaches; none for a path outside the
    * request parameters, the request body and the response body properties.
    */
   public static Optional<MemoryField> learnedAt(String path) {
      String bare = INDEXES.matcher(Optional.ofNullable(path).orElse("")).replaceAll("");
      return PLACES.stream().filter(bare::startsWith).findFirst().map(place -> bare.substring(place.length()))
            .flatMap(MemoryField::named);
   }

   /**
    * Whether its last segment names a credential ({@code password},
    * {@code accessToken}, {@code api_key}, {@code pin}): nothing is learned for it
    * (§11 Données).
    */
   public boolean namesCredential() {
      String last = name.substring(name.lastIndexOf('.') + 1).toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9]", "");
      return CREDENTIAL.matcher(last).matches();
   }

   /** Whether a memory file whose key is this text targets this field. */
   public boolean isNamed(String key) {
      return name.equalsIgnoreCase(Optional.ofNullable(key).orElse("").strip());
   }

   /** The file a first promotion of this field creates: {@code <field>.yaml}. */
   public DictionaryName fileName() {
      return new DictionaryName(name + ".yaml");
   }

   private static boolean fits(String name) {
      return name != null && name.length() <= LONGEST && SHAPE.matcher(name).matches();
   }
}
