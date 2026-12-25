namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in Java (FR-410): « acme-payments » gives the package <c>generated.acmepayments</c> and the class
/// <c>AcmePaymentsClient</c>, in <c>src/main/java/generated/</c>, where Maven and Gradle look for it. The package of the company
/// (<c>com.acme</c>) is not known from the contract.
/// </summary>
internal sealed record JavaClientNaming : PackageClientNaming
{
    public override string Root => "src/main/java/generated";

    protected override string Separator => string.Empty;

    /// <summary>Kiota writes the code of such a package in a folder <c>escaped</c> of it: the words of Java, then the names its own code uses.</summary>
    protected override IReadOnlySet<string> Reserved { get; } = new HashSet<string>
    {
        "abstract", "assert", "boolean", "break", "byte", "case", "catch", "char", "class", "const", "continue", "default", "do", "double", "else", "enum", "extends",
        "false", "final", "finally", "float", "for", "goto", "if", "implements", "import", "instanceof", "int", "interface", "long", "native", "new", "null", "package",
        "private", "protected", "public", "return", "short", "static", "strictfp", "super", "switch", "synchronized", "this", "throw", "throws", "transient", "true", "try",
        "void", "volatile", "while",
        "baserequestbuilder", "bigdecimal", "collection", "equals", "finalize", "getclass", "hashmap", "inputstream", "map", "multipartbody", "notify", "notifyall",
        "object", "objects", "tostring", "wait",
    };

    /// <summary>The package as the code declares it, <c>generated.acmepayments</c>: the path of its folder from the root of the sources.</summary>
    public override string NamespaceOf(string space) => "generated." + space;
}
