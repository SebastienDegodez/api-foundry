package io.github.qa.foundry.app.traffic;

/** The API whose candidates a person opens: its name and version. */
public record CandidatesRequest(String apiName, String apiVersion) {
}
