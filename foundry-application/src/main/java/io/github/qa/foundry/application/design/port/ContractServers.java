package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.ContractDocument;
import java.util.List;

/**
 * The hosts a contract's servers name (E2.17): those of its {@code servers}, at
 * its root, its paths and its operations, a variable taking its default,
 * without port; none for a relative server or a document it cannot read.
 */
public interface ContractServers {
   List<String> hostsOf(ContractDocument document);
}
