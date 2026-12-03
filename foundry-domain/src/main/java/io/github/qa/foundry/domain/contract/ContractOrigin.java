package io.github.qa.foundry.domain.contract;

/**
 * Where an audited contract comes from (E1.1, E1.19): its source and its
 * artifact, the file name Microcks gives the contract or the path of the file,
 * as a SARIF report locates it.
 */
public record ContractOrigin(SourceKind source, String artifact) {
   public ContractOrigin {
      if (artifact.isBlank()) {
         throw new IllegalArgumentException("A contract origin names its artifact");
      }
   }

   /**
    * The key of the contract in its team space:
    * {@code microcks:Order API-1.3.yaml}, {@code git:openapi.yaml}.
    */
   public String key() {
      return source.identifier() + ":" + artifact;
   }
}
