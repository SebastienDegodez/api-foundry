package io.github.qa.foundry.domain.design;

/**
 * A dictionary whose targeted field is no parameter and no property of the
 * contract (story #55 AC-03): its file name and that field.
 */
public record UnusedDictionary(String file, String field) {
}
