package io.github.qa.foundry.application.contract.port;

import io.github.qa.foundry.domain.contract.ContractEdit;
import java.util.List;

/**
 * Gateway: « Apply these edits to this contract text, changing nothing else. »
 * (E1.15) The text is never re-serialised: a reference is replaced inside its
 * value, a response is inserted as new lines; every other line, its comments,
 * {@code $ref} and {@code x-*} extensions, and its line endings stay byte for
 * byte. An edit whose place is not written in block YAML is refused, the others
 * are applied. Refuses with {@link ContractNotReadable} a text no audit could
 * read.
 */
@FunctionalInterface
public interface ContractEditor {
   EditedContract edit(String content, List<ContractEdit> edits);
}
