package io.github.qa.foundry.app.shared;

import java.util.Map;

/** The web page's labels in one language: its tag and the {@code ui.*} keys. */
public record UiMessages(String language, Map<String, String> messages) {
}
