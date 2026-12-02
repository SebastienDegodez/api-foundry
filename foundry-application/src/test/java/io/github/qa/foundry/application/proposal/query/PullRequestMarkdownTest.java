package io.github.qa.foundry.application.proposal.query;

import static org.junit.jupiter.api.Assertions.assertEquals;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * What a producer named is escaped in the pull request text, so it can open
 * neither a link, a heading nor an emphasis; an underscore inside a word is
 * kept as written, GitHub never reading it as emphasis (E1.20).
 */
class PullRequestMarkdownTest {
   @ParameterizedTest(name = "{0} → {1}")
   @CsvSource(delimiter = '|', quoteCharacter = '"', value = {"SOLD_OUT|SOLD_OUT",
         "declared.error 409 order_id SOLD_OUT|declared.error 409 order_id SOLD_OUT", "_private|\\_private",
         "trailing_|trailing\\_", "a _b_ c|a \\_b\\_ c", "__init__|\\_\\_init\\_\\_", "*bold*|\\*bold\\*",
         "[x](https://evil.example)|\\[x\\](https://evil.example)", "ping @octocat|ping \\@octocat",
         "# heading|\\# heading", "a\\b|a\\\\b"})
   void escapesWhatMarkdownReadsButAnUnderscoreInsideAWord(String named, String written) {
      assertEquals(written, PullRequestMarkdown.escaped(named));
   }

   @ParameterizedTest(name = "{0} → {1}")
   @CsvSource(delimiter = '|', quoteCharacter = '"', value = {"examples/a.yaml|`examples/a.yaml`", "a`b|``a`b``",
         "\"`x\"|\"`` `x ``\"", "\"x`\"|\"`` x` ``\"", "\"a``b\"|\"```a``b```\""})
   void aCodeSpanNoBacktickOfTheTextCanCloseEarly(String path, String written) {
      assertEquals(written, PullRequestMarkdown.code(path));
   }
}
