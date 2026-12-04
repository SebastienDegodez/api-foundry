package io.github.qa.foundry.application.feature.scenarioworkflows;

import io.github.qa.foundry.domain.design.AnswerTerms;
import io.github.qa.foundry.domain.design.ContractLink;
import io.github.qa.foundry.domain.design.ContractLinks;
import io.github.qa.foundry.domain.design.DeclaredParameter;
import io.github.qa.foundry.domain.design.DeclaredParameters;
import io.github.qa.foundry.domain.design.EnumeratedField;
import io.github.qa.foundry.domain.design.EnumeratedFields;
import io.github.qa.foundry.domain.design.ExampleScalars;
import io.github.qa.foundry.domain.design.LinkParameter;
import io.github.qa.foundry.domain.design.LinkTarget;
import io.github.qa.foundry.domain.design.NamedExample;
import io.github.qa.foundry.domain.design.NamedExamples;
import io.github.qa.foundry.domain.design.OperationAddress;
import io.github.qa.foundry.domain.design.OperationAnswer;
import io.github.qa.foundry.domain.design.OperationBehaviour;
import io.github.qa.foundry.domain.design.OperationFacts;
import io.github.qa.foundry.domain.design.ParameterPlace;
import io.github.qa.foundry.domain.design.SuccessStatus;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.design.WorkflowOperation;
import io.github.qa.foundry.domain.design.WorkflowOperations;
import io.github.qa.foundry.domain.design.WorkflowSource;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Pattern;

/**
 * Order API 1.3 as the Background of scenario-workflows.feature describes it,
 * in the shape the {@code WorkflowContracts} gateway answers: each operation
 * with its operationId, its path parameters, its success status, its named
 * examples and their scalar values, its links and the enumerated properties of
 * its success body. The swagger-parser reading of the same contract is proven
 * by the foundry-infrastructure tests and the walking skeleton.
 */
public final class OrderApiWorkflowContract {
   private static final Pattern PATH_PARAMETER = Pattern.compile("\\{([^}]+)}");

   private final Map<OperationKey, Draft> operations = new LinkedHashMap<>();

   public void operation(String key, String identifier, int status, List<String> examples, String links) {
      Draft draft = new Draft(new OperationKey(key), identifier, status);
      examples.forEach(example -> draft.examples.put(example, new Scalars()));
      Arrays.stream(links.split(";")).map(String::strip).filter(link -> !link.isEmpty()).forEach(draft::link);
      operations.put(draft.key, draft);
   }

   /** One more named example of the operation, after those it already holds. */
   public void example(String identifier, String example) {
      draft(identifier).examples.put(example, new Scalars());
   }

   public void parameter(String identifier, String example, String parameter, String value) {
      draft(identifier).examples.get(example).parameters.put(parameter, value);
   }

   public void body(String identifier, String example, String pointer, String value) {
      draft(identifier).examples.get(example).body.put(pointer, value);
   }

   public void enumerate(String identifier, String field, List<String> values) {
      draft(identifier).fields.add(new EnumeratedField(field, values));
   }

   public WorkflowContract contract() {
      return new WorkflowContract(new WorkflowSource("order-api", "../order-api-1.3.yaml"),
            new WorkflowOperations(operations.values().stream().map(Draft::operation).toList()));
   }

   private Draft draft(String identifier) {
      return operations.values().stream().filter(draft -> draft.identifier.equals(identifier)).findFirst()
            .orElseThrow();
   }

   private static final class Draft {
      private final OperationKey key;
      private final String identifier;
      private final int status;
      private final SequencedMap<String, Scalars> examples = new LinkedHashMap<>();
      private final List<ContractLink> links = new ArrayList<>();
      private final List<EnumeratedField> fields = new ArrayList<>();

      Draft(OperationKey key, String identifier, int status) {
         this.key = key;
         this.identifier = identifier;
         this.status = status;
      }

      /** {@code payOrder orderId=$response.body#/id}. */
      void link(String written) {
         String[] parts = written.split(" ", 2);
         String[] parameter = parts[1].strip().split("=", 2);
         links.add(new ContractLink(new LinkTarget(Optional.of(parts[0]), Optional.empty()),
               List.of(new LinkParameter(parameter[0], parameter[1]))));
      }

      WorkflowOperation operation() {
         List<DeclaredParameter> parameters = PATH_PARAMETER.matcher(key.value()).results()
               .map(match -> new DeclaredParameter(match.group(1), ParameterPlace.PATH)).toList();
         return new WorkflowOperation(key,
               new OperationFacts(new OperationAddress(Optional.of(identifier), new DeclaredParameters(parameters)),
                     new OperationBehaviour(
                           new OperationAnswer(Optional.of(new SuccessStatus(status)),
                                 new AnswerTerms(new EnumeratedFields(fields), new ContractLinks(links))),
                           new NamedExamples(examples.entrySet().stream()
                                 .map(example -> new NamedExample(example.getKey(),
                                       new ExampleScalars(example.getValue().parameters, example.getValue().body)))
                                 .toList()))));
      }
   }

   private static final class Scalars {
      private final SequencedMap<String, String> parameters = new LinkedHashMap<>();
      private final SequencedMap<String, String> body = new LinkedHashMap<>();
   }
}
