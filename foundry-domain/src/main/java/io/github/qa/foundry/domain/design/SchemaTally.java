package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;

/**
 * What {@code schema.inference v1} observed at one place of a body (PRD §8):
 * the kinds of its values and, for objects and arrays, what they held.
 */
final class SchemaTally {
   private static final String TYPE = "type";
   private static final String NULL = "null";
   private static final String CONFLICT = "x-foundry-type-conflict";

   private final KindTally kinds = new KindTally();
   private final NestedTallies nested = new NestedTallies();

   void add(BodyValue value, InferenceBudget budget) {
      kinds.add(value.kind());
      value.nestInto(nested, budget);
   }

   int present() {
      return kinds.present();
   }

   /**
    * Its JSON Schema: its type ({@code [string, "null"]} with {@code null};
    * {@code null} alone only when no masked value hid another type), its
    * properties and required ones, or its items; none of that but the types and
    * their counts on a conflict; no observed value ever.
    */
   DocumentMapping schema() {
      KindShares shares = kinds.shares();
      if (shares.conflict()) {
         return Documents.mapping(CONFLICT, shares.conflictNode());
      }
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      shares.definite().stream().findFirst().map(share -> type(share, shares.has(ObservedKind.NULL))).or(() -> shares
            .shares().stream().findFirst().filter(share -> kinds.masked() == 0).map(share -> Documents.text(NULL)))
            .ifPresent(type -> entries.put(TYPE, type));
      entries.putAll(nested.schema(kinds.objects()));
      return new DocumentMapping(entries);
   }

   private static DocumentNode type(KindShare share, boolean nullable) {
      DocumentText type = Documents.text(share.kind().type());
      return nullable ? new DocumentSequence(List.of(type, Documents.text(NULL))) : type;
   }

   /**
    * The fields under it, itself too when it is a conflict, the root of a body or
    * items.
    */
   void unlisted(SchemaPath at, List<InferredField> into) {
      KindShares shares = kinds.shares();
      if (shares.conflict()) {
         into.add(field(at, new Presence(present(), present()), shares));
      }
      listNested(at, shares, into);
   }

   /**
    * Itself, a property present in that many of the objects that could carry it,
    * then its fields.
    */
   void listed(SchemaPath at, int of, List<InferredField> into) {
      KindShares shares = kinds.shares();
      into.add(field(at, new Presence(present(), of), shares));
      listNested(at, shares, into);
   }

   private void listNested(SchemaPath at, KindShares shares, List<InferredField> into) {
      if (!shares.conflict()) {
         nested.fields(at, kinds.objects(), into);
      }
   }

   /** How many member names under it were not written. */
   int hiddenNames() {
      return nested.hiddenNames(kinds.objects());
   }

   /** Adds what it observed to the target, as if the target had observed it. */
   void mergeInto(SchemaTally target) {
      kinds.mergeInto(target.kinds);
      nested.mergeInto(target.nested);
   }

   private static InferredField field(SchemaPath at, Presence presence, KindShares shares) {
      return new InferredField(at, new FieldObservation(presence, shares));
   }
}
