package io.github.qa.foundry.domain.teamcontext;

import java.util.List;

/**
 * One dictionary of a team space (E1.1, PRD §10): its file name, the field it
 * targets and its values as text, in file order.
 */
public record TeamDictionary(DictionaryName name, String field, List<String> values) {
}
