# Test design core: names that differ from the Java

Read before porting a class that uses the generation core (Arazzo, scenarios, traffic). One line per decision: Java → C# (why).

- SchemaConstraints.pattern(String) -> SchemaConstraints.OfPattern (a static method cannot share the name of the Pattern property)
- BigDecimal -> Foundry.Domain.SharedKernel.BigDecimal (new class by wave 1: unscaled BigInteger + int scale, Java semantics: Equals compares scale, CompareTo not; ctor BigDecimal(string) throws FormatException (Java NumberFormatException); BigDecimal.ValueOf(long), Zero/One/Ten, Add/Subtract/Multiply/Negate/Abs/Signum/Scale, Divide(divisor, scale, RoundingMode), SetScale(n[, mode]), StripTrailingZeros, MovePointLeft, ToBigInteger, ToPlainString, ToString = Java toString)
- RoundingMode -> Foundry.Domain.SharedKernel.RoundingMode (Java enum: Up, Down, Ceiling, Floor, HalfUp, HalfDown, HalfEven, Unnecessary)
- SchemaSpec -> SchemaSpecification (abbreviation; its constructors, Structure, Constraints, Description, Declared as in Java); Properties.schema(name) -> Properties.Schema(name)
- PlainText.IsSpace -> made public (Java Character.isWhitespace) in SharedKernel/PlainText.cs by wave 1
- AlgorithmNotFound, ContractWithoutOperation, DuplicateAlgorithm, DuplicateOperation, TechniqueNotSupported, UnsupportedPattern (internal) -> <Name>Exception (CA1710), const string Reason = Java reason code (e.g. "AlgorithmNotFound"); accessors keep property names (Algorithm, Operation, Technique; DuplicateAlgorithm: Algorithm, FirstSource(), SecondSource() methods)
- Draws -> IDraws (Below, AnyLong, OneOf<T>(IReadOnlyList<T>)), DrawSource -> IDrawSource (DrawsFor), PatternNode -> IPatternNode (internal)
- Optional<T> in the design types -> nullable T? (e.g. LinkTarget(string? Identifier, OperationKey? Operation), ExampleLabel(Technique, ScenarioTrace? Scenario)); Optional<List<T>> -> IReadOnlyList<T>?
- List<T> record components -> SharedKernel ValueList<T> (collection expression [..] builds it)
- Java enums with only a text/code/identifier accessor (Constraint, DesignNoticeReason, GapReason, LinkOrigin, ParameterPlace, DivergenceImpact, DivergenceLevel) -> C# enum (PascalCase members) + static <Enum>Extensions class: constraint.Text(), reason.Text(), place.Code(), impact.Identifier(), impact.Worst(other), level.Identifier() (METHODS, not properties)
- Technique, DivergenceRule, ValueLanguage (Java enums with fields/static factories) -> sealed classes with static properties (Technique.Nominal, Technique.DeclaredError, DivergenceRule.RequiredFieldAbsent, ValueLanguage.Fr/En ...), static Values list; Technique.Text and Technique.Algorithm() as in java2cs output
- FieldPartition.outside(schema, value) -> FieldPartition.OutsideRule and outsideText -> OutsideTextRule (a static member cannot share the name of the static field Outside; Java enum constants OUTSIDE/ABSENT/VALID are fields Outside/Absent/Valid)
- DesignAlgorithm.reference()/values -> IDesignAlgorithm.Reference (property) / Values(); ValueSource.rank() -> IValueSource.Rank (property), ValueOf, AlternativesOf (default interface method)
- Properties.names()/required() stay methods Names()/Required(); SchemaSpecification.Type/Enumeration/Format/Pattern/Length/Range are internal properties, Structure/Constraints public properties, Description() a method
- AnsweredOperation.answers(): Java Map.copyOf (unordered) -> insertion-ordered IReadOnlyDictionary; WrittenAiOutputs.operations() -> property Operations
- JsonMembers.of/object (Java IndexOutOfBoundsException on a truncated text) -> IndexOutOfRangeException (JsonStrings.Between throws it for substring too); JsonMembers.object's IllegalArgumentException -> ArgumentException(JsonMembers.NotAnObject = "not-a-json-object"). Catch IndexOutOfRangeException where Java caught IndexOutOfBoundsException on JsonMembers.
- JsonMembers.member(name) -> string? Member(name) (null = absent); JsonText.members/elements -> internal OrderedDictionary<string, ExampleValue>? Members(ExampleValue) / IReadOnlyList<ExampleValue>? Elements(ExampleValue) (null = Optional.empty)
- JsonMembers.names() -> Names() method; JsonMembers.object -> Object (internal static)
- NEW internal helpers (wave 1): Unaccented.Of(string) (Java Normalizer NFD + remove \p{M}; invariant globalization has no normalization), OrderedMaps.Copy/SameEntries/EntriesHash (LinkedHashMap copy / Map.equals), JsonStrings.Between(text,start,end) (Java substring, throws IndexOutOfRangeException)
- Java SequencedMap<K,V> parameters/components -> IReadOnlyDictionary<K,V> in the ctor (copied into an insertion-ordered OrderedDictionary), exposed as IReadOnlyDictionary<K,V> (ExampleScalars.Parameters/Body)
- Java String.format zero-padding -> ToString("D2", CultureInfo.InvariantCulture) (no string.Format)
- UnusedDictionary -> UnusedDictionaryTarget (CA1711: a type name may not end in 'Dictionary'); record (File, Field)
- AiExamplesFile.flagged(written) -> static AiExamplesFile.Flagged(written) (CA1822: uses no instance data)
- BigDecimal has no IComparable (CA1036): use a.CompareTo(b) (value comparison, ignores scale); Equals compares scale like Java
- JsonMembers.of/object on a truncated text: .NET raises IndexOutOfRangeException (indexing) or ArgumentOutOfRangeException (slicing), where Java raised IndexOutOfBoundsException: catch both (ObservedDocument.Of does); CA2201 forbids throwing them by hand so the raw ones are kept
- ValueOrigin static factories keep their Java names as methods: Contract(), Dictionary(file), Memory(file), SetBy(label), MicrocksExpression(), SuggestedBy(provider, model[, skill]), Gherkin(scenario), DispatchKey(), Observed(), Masked(), GeneratedBy(algorithm)
- FieldPosition.valuePath() stays ValuePath() (method named as its return type; the body qualifies the type as Design.ValuePath)
- ValueLanguage.FR/EN -> ValueLanguage.Fr / ValueLanguage.En (abstract class with private nested sealed subclasses); phone/postalCode internal: Phone(draws), PostalCode(draws); Names is an internal property, Country()/Currency() internal methods
- PersonNames is internal sealed record (First, Last); email/firstName/lastName take IDraws
- Java ExampleValue.isNumber/isText/text -> internal IsNumber()/IsText()/Text(); ExampleValue.Json record property; EmptyObject static
- ScenarioReference ctor/Parse refusals: ArgumentException with the reason code const ScenarioReference.NamesNoFeatureOrScenario / NotWritten (not the Java sentence)
- ValueDictionary -> DictionaryFile (CA1711: a type name may not end in Dictionary); ctor (file, field, values), File, Entries, Field as in Java
