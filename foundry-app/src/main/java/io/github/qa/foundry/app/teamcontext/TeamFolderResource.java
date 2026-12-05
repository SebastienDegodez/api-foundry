package io.github.qa.foundry.app.teamcontext;

import io.github.qa.foundry.app.proposal.CallerReviewer;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.command.ConfidenceThresholdEdit;
import io.github.qa.foundry.application.proposal.command.SpaceSettingsEdit;
import io.github.qa.foundry.application.teamcontext.query.RetrieveSpaceSettings;
import io.github.qa.foundry.application.teamcontext.query.RetrieveSpaceSettingsHandler;
import io.github.qa.foundry.application.teamcontext.query.SpaceSettings;
import io.github.qa.foundry.application.design.query.DictionaryProposalList.ProposedValue;
import io.github.qa.foundry.application.design.query.ListDictionaryProposalsHandler;
import io.github.qa.foundry.application.proposal.command.DictionaryAddition;
import io.github.qa.foundry.application.proposal.command.DictionaryEdit;
import io.github.qa.foundry.application.proposal.command.MemoryPromotion;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequestHandler;
import io.github.qa.foundry.application.proposal.command.TeamFolderEdit;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChange;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChangeHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamFolder;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamFolderHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamFolderOverview;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;
import org.jboss.resteasy.reactive.RestResponse;

/**
 * The caller's team folder as the Context screen edits it (E5.3): its
 * dictionaries, its confidence threshold and the learned values it promotes
 * into its memory (E4.2), the values of its traffic it promotes into the
 * dictionary they are proposed to (E4.7), the preview of the pull request of an
 * edit with the flags of its no-secret check (E1.10), and its opening onto a
 * repository the team space allows; and the pull request language and the
 * retention of the Settings screen (PRD §19, §10), read and changed the same
 * way. Nothing is written in the team folder: every change leaves as a pull
 * request.
 */
@Path("/api/team-folder")
@Produces(MediaType.APPLICATION_JSON)
public class TeamFolderResource {
   private final RetrieveTeamFolderHandler retrieveTeamFolder;
   private final PreviewTeamFolderChangeHandler previewChange;
   private final OpenTeamFolderPullRequestHandler openPullRequest;
   private final ListDictionaryProposalsHandler dictionaryProposals;
   private final RetrieveSpaceSettingsHandler retrieveSettings;
   private final CallerTeamSpace caller;
   private final CallerReviewer reviewer;

   public TeamFolderResource(RetrieveTeamFolderHandler retrieveTeamFolder, PreviewTeamFolderChangeHandler previewChange,
         OpenTeamFolderPullRequestHandler openPullRequest, ListDictionaryProposalsHandler dictionaryProposals,
         RetrieveSpaceSettingsHandler retrieveSettings, CallerTeamSpace caller, CallerReviewer reviewer) {
      this.retrieveTeamFolder = retrieveTeamFolder;
      this.previewChange = previewChange;
      this.openPullRequest = openPullRequest;
      this.dictionaryProposals = dictionaryProposals;
      this.retrieveSettings = retrieveSettings;
      this.caller = caller;
      this.reviewer = reviewer;
   }

   @GET
   public TeamFolderOverview overview() {
      return retrieveTeamFolder.handle(new RetrieveTeamFolder(caller.teamSpaceId()));
   }

   @POST
   @Path("dictionaries/{name}/preview")
   @Consumes(MediaType.APPLICATION_JSON)
   public TeamFolderChangeView previewDictionary(@PathParam("name") String name, DictionaryInput input,
         HttpHeaders headers) {
      return preview(new DictionaryEdit(name, text(input)), headers);
   }

   @POST
   @Path("dictionaries/{name}/pull-request")
   @Consumes(MediaType.APPLICATION_JSON)
   public RestResponse<OpenedPullRequestView> openDictionary(@PathParam("name") String name, DictionaryInput input) {
      DictionaryInput edited = Optional.ofNullable(input).orElse(new DictionaryInput(null, null, null, null));
      return open(new DictionaryEdit(name, text(edited)), edited.forge(), edited.repository(), edited.base());
   }

   @POST
   @Path("confidence-threshold/preview")
   @Consumes(MediaType.APPLICATION_JSON)
   public TeamFolderChangeView previewThreshold(ThresholdInput input, HttpHeaders headers) {
      return preview(new ConfidenceThresholdEdit(threshold(input)), headers);
   }

   @POST
   @Path("confidence-threshold/pull-request")
   @Consumes(MediaType.APPLICATION_JSON)
   public RestResponse<OpenedPullRequestView> openThreshold(ThresholdInput input) {
      ThresholdInput edited = Optional.ofNullable(input).orElse(new ThresholdInput(null, null, null, null));
      return open(new ConfidenceThresholdEdit(threshold(edited)), edited.forge(), edited.repository(), edited.base());
   }

   @POST
   @Path("memory/preview")
   @Consumes(MediaType.APPLICATION_JSON)
   public TeamFolderChangeView previewMemory(MemoryInput input, HttpHeaders headers) {
      MemoryInput promoted = Optional.ofNullable(input).orElse(new MemoryInput(null, null, null, null, null));
      return preview(new MemoryPromotion(promoted.field(), promoted.value()), headers);
   }

   @POST
   @Path("memory/pull-request")
   @Consumes(MediaType.APPLICATION_JSON)
   public RestResponse<OpenedPullRequestView> openMemory(MemoryInput input) {
      MemoryInput promoted = Optional.ofNullable(input).orElse(new MemoryInput(null, null, null, null, null));
      return open(new MemoryPromotion(promoted.field(), promoted.value()), promoted.forge(), promoted.repository(),
            promoted.base());
   }

   @POST
   @Path("dictionary-value/preview")
   @Consumes(MediaType.APPLICATION_JSON)
   public TeamFolderChangeView previewDictionaryValue(MemoryInput input, HttpHeaders headers) {
      return preview(addition(input), headers);
   }

   @POST
   @Path("dictionary-value/pull-request")
   @Consumes(MediaType.APPLICATION_JSON)
   public RestResponse<OpenedPullRequestView> openDictionaryValue(MemoryInput input) {
      MemoryInput promoted = Optional.ofNullable(input).orElse(new MemoryInput(null, null, null, null, null));
      return open(addition(promoted), promoted.forge(), promoted.repository(), promoted.base());
   }

   @GET
   @Path("settings")
   public SpaceSettings settings() {
      return retrieveSettings.handle(new RetrieveSpaceSettings(caller.teamSpaceId()));
   }

   @POST
   @Path("settings/preview")
   @Consumes(MediaType.APPLICATION_JSON)
   public TeamFolderChangeView previewSettings(SettingsInput input, HttpHeaders headers) {
      return preview(settingsEdit(input), headers);
   }

   @POST
   @Path("settings/pull-request")
   @Consumes(MediaType.APPLICATION_JSON)
   public RestResponse<OpenedPullRequestView> openSettings(SettingsInput input) {
      SettingsInput edited = Optional.ofNullable(input).orElse(new SettingsInput(null, null, null, null, null));
      return open(settingsEdit(edited), edited.forge(), edited.repository(), edited.base());
   }

   private static SpaceSettingsEdit settingsEdit(SettingsInput input) {
      return Optional.ofNullable(input).map(edited -> new SpaceSettingsEdit(edited.language(), edited.retentionDays()))
            .orElse(new SpaceSettingsEdit(null, null));
   }

   /**
    * The addition of a value observed in traffic to the dictionary Test design
    * proposes it to; {@code ObservedValueNotFound} when it proposes none, before
    * any pull request is prepared (E4.7).
    */
   private DictionaryAddition addition(MemoryInput input) {
      MemoryInput promoted = Optional.ofNullable(input).orElse(new MemoryInput(null, null, null, null, null));
      ProposedValue proposed = dictionaryProposals.proposed(caller.teamSpaceId(), promoted.field(), promoted.value());
      return new DictionaryAddition(proposed.dictionary(), proposed.value());
   }

   private TeamFolderChangeView preview(TeamFolderEdit edit, HttpHeaders headers) {
      return TeamFolderChangeView.of(
            previewChange.handle(new PreviewTeamFolderChange(caller.teamSpaceId(), edit, reviewer.reviewer())),
            Messages.of(headers));
   }

   private RestResponse<OpenedPullRequestView> open(TeamFolderEdit edit, String forge, String repository, String base) {
      OpenedPullRequest opened = openPullRequest
            .handle(new OpenTeamFolderPullRequest(caller.teamSpaceId(), edit, reviewer.reviewer(),
                  RepositoryBranch.of(Forge.named(Optional.ofNullable(forge).orElse("github")), repository, base)));
      return RestResponse.ResponseBuilder.<OpenedPullRequestView>created(opened.address())
            .entity(new OpenedPullRequestView(opened.address().toString(), opened.branch().value())).build();
   }

   private static String text(DictionaryInput input) {
      return Optional.ofNullable(input).map(DictionaryInput::text).orElse("");
   }

   private static String threshold(ThresholdInput input) {
      return Optional.ofNullable(input).map(ThresholdInput::threshold).orElse("");
   }

   /**
    * A dictionary's edited text and, to open its pull request, the repository and
    * base branch on their forge ({@code github} unless named).
    */
   public record DictionaryInput(String text, String forge, String repository, String base) {
   }

   /**
    * A confidence threshold as typed and, to open its pull request, the repository
    * and base branch on their forge ({@code github} unless named).
    */
   public record ThresholdInput(String threshold, String forge, String repository, String base) {
   }

   /**
    * A learned value promoted into {@code .foundry/memory/} (E4.2), or a value
    * observed in traffic promoted into its dictionary (E4.7), and, to open its
    * pull request, the repository and base branch on their forge ({@code github}
    * unless named).
    */
   public record MemoryInput(String field, String value, String forge, String repository, String base) {
   }

   /**
    * The settings of the Settings screen a person changed, each left out when
    * unchanged: the pull request language and the retention in days, as typed;
    * and, to open its pull request, the repository and base branch on their forge
    * ({@code github} unless named).
    */
   public record SettingsInput(String language, String retentionDays, String forge, String repository, String base) {
   }

   /** The pull request opened, as JSON: its address and its branch. */
   public record OpenedPullRequestView(String address, String branch) {
   }
}
