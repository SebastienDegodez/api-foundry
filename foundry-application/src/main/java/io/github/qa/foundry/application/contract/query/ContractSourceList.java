package io.github.qa.foundry.application.contract.query;

import java.util.List;
import java.util.Optional;

/**
 * Read Model of the Sources screen (zone 2, primary and secondary) and of the
 * Contract vs traffic screen (zone 4, secondary sources), E2.4: each API the
 * team space owns or shares, by its name, with its primary source, its
 * secondary source when both Microcks and the repository hold it, and how the
 * secondary compares with the primary; the sources that did not answer.
 */
public record ContractSourceList(List<ContractSourcesView> apis, List<String> unreached) {
   /** The secondary has the shape of its primary. */
   public static final String IN_SYNC = "in-sync";
   /** The secondary differs from its primary on some operations. */
   public static final String DIFFERS = "differs";
   /** No secondary, or a text that could not be compared. */
   public static final String NOT_COMPARED = "not-compared";

   public ContractSourceList {
      apis = List.copyOf(apis);
      unreached = List.copyOf(unreached);
   }

   /**
    * One API: its name, the version of its primary copy, its primary and secondary
    * source, the comparison ({@value #IN_SYNC}, {@value #DIFFERS} or
    * {@value #NOT_COMPARED}) and the operations its changes name.
    */
   public record ContractSourcesView(String apiName, String apiVersion, SourceView primary,
         Optional<SourceView> secondary, String comparison, int operations) {
   }

   /**
    * One copy of a contract: its source, its artifact and its key
    * ({@code git:openapi.yaml}).
    */
   public record SourceView(String source, String artifact, String key) {
   }
}
