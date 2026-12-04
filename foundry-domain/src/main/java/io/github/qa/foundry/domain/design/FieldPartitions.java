package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The partitions of the fields of one call, in the order the contract declares
 * them (E2.16): two calls of the same partitions fall in the same class.
 */
record FieldPartitions(List<FieldPartition> partitions) {
   FieldPartitions {
      partitions = List.copyOf(partitions);
   }
}
