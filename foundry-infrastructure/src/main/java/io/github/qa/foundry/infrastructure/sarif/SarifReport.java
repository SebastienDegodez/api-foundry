package io.github.qa.foundry.infrastructure.sarif;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.SerializationFeature;
import com.fasterxml.jackson.databind.node.ArrayNode;
import com.fasterxml.jackson.databind.node.ObjectNode;
import io.github.qa.foundry.domain.contract.ContractAudit;
import io.github.qa.foundry.domain.contract.Finding;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.RuleCitation;
import io.github.qa.foundry.domain.contract.RuleFamily;
import io.github.qa.foundry.domain.contract.SiteKind;
import java.io.UncheckedIOException;
import java.net.URI;
import java.net.URISyntaxException;
import java.util.List;

/**
 * Writes the findings of one contract audit as a SARIF 2.1.0 log (E1.19), the
 * format code review tools read: one run of the tool {@value #TOOL}, one
 * {@code result} per finding (its rule, level, message, one physical location
 * per place — the contract's artifact and line — and the operation or component
 * as logical location), one {@code reportingDescriptor} per rule cited with its
 * version, family and explanation. A contract without defect gives a run
 * without result. The same audit gives the same bytes.
 */
public final class SarifReport {
   static final String TOOL = "Microcks Foundry";
   private static final String SCHEMA = "https://json.schemastore.org/sarif-2.1.0.json";
   private static final String INFORMATION = "https://github.com/SebastienDegodez/microcks-foundry";
   private static final String FILE_SCHEME = "file:";

   private final ObjectMapper json = new ObjectMapper().enable(SerializationFeature.INDENT_OUTPUT);
   private final RuleWording wording;

   public SarifReport(RuleWording wording) {
      this.wording = wording;
   }

   /** The SARIF log of this audit, as text. */
   public String write(ContractAudit audit) {
      ObjectNode log = json.createObjectNode();
      log.put("$schema", SCHEMA);
      log.put("version", "2.1.0");
      ObjectNode run = log.putArray("runs").addObject();
      List<RuleCitation> rules = audit.report().findings().citations();
      ObjectNode driver = run.putObject("tool").putObject("driver");
      driver.put("name", TOOL);
      driver.put("informationUri", INFORMATION);
      ObjectNode ruleset = driver.putObject("properties");
      ruleset.put("ruleset", audit.report().ruleset().text());
      ArrayNode disabled = ruleset.putArray("disabledRules");
      audit.report().ruleset().disabled().values().forEach(rule -> disabled.add(rule.text()));
      ArrayNode descriptors = driver.putArray("rules");
      rules.forEach(rule -> descriptor(descriptors.addObject(), rule));
      ArrayNode results = run.putArray("results");
      String artifact = artifact(audit.contract().origin().artifact());
      audit.report().findings().values()
            .forEach(finding -> result(results.addObject(), finding, rules.indexOf(finding.citation()), artifact));
      return text(log);
   }

   private void descriptor(ObjectNode descriptor, RuleCitation rule) {
      descriptor.put("id", rule.rule().identity().id());
      descriptor.put("name", rule.rule().identity().text());
      descriptor.putObject("shortDescription").put("text", wording.title(rule.rule().identity()));
      descriptor.putObject("fullDescription").put("text", wording.explanation(rule.rule().identity()));
      descriptor.putObject("defaultConfiguration").put("level", rule.level().identifier());
      ObjectNode properties = descriptor.putObject("properties");
      properties.put("version", rule.rule().identity().version());
      properties.put("family", rule.rule().family().identifier());
   }

   private void result(ObjectNode result, Finding finding, int ruleIndex, String artifact) {
      RuleCitation citation = finding.citation();
      result.put("ruleId", citation.rule().identity().id());
      result.put("ruleIndex", ruleIndex);
      result.put("level", citation.level().identifier());
      result.putObject("message").put("text",
            wording.message(citation.rule().identity(), finding.observation().arguments().values()) + ". "
                  + wording.explanation(citation.rule().identity()) + " (" + citation.rule().identity().text() + ")");
      if (citation.rule().family() == RuleFamily.SECURITY) {
         result.putObject("properties").put("owaspCategory", finding.observation().arguments().values().getFirst());
      }
      ArrayNode locations = result.putArray("locations");
      finding.observation().locations().values()
            .forEach(location -> location(locations.addObject(), location, artifact));
   }

   private static void location(ObjectNode node, Location location, String artifact) {
      ObjectNode physical = node.putObject("physicalLocation");
      physical.putObject("artifactLocation").put("uri", artifact);
      physical.putObject("region").put("startLine", location.line().number());
      ObjectNode logical = node.putArray("logicalLocations").addObject();
      logical.put("fullyQualifiedName", location.site().name());
      logical.put("kind", location.site().kind() == SiteKind.OPERATION ? "function" : "type");
   }

   /**
    * The artifact as a relative URI reference ({@code Order%20API-1.3.yaml}), or
    * as the {@code file:} URI it already is.
    */
   private static String artifact(String path) {
      if (path.startsWith(FILE_SCHEME)) {
         return path;
      }
      try {
         return new URI(null, null, path, null).toASCIIString();
      } catch (URISyntaxException notAPath) {
         throw new IllegalArgumentException("Not a path: " + path, notAPath);
      }
   }

   private String text(ObjectNode log) {
      try {
         return json.writeValueAsString(log) + "\n";
      } catch (JsonProcessingException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }
}
