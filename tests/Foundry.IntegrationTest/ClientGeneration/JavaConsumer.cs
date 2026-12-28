using System.Text;
using System.Xml.Linq;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The Java of a person who calls the client Kiota generated in their repository (<see cref="ClientConsumer"/>): their Maven
/// project declares each package at the version Kiota lists, what they bring being at the one these packages name. Maven
/// compiles it without the network, from what the installation downloaded. The image is not the Alpine one: its Java 8 knows no
/// elliptic curve, which a server may ask for.
/// </summary>
public sealed class JavaConsumer() : ClientConsumer("maven:3.9-eclipse-temurin-" + Oldest + "@sha256:0f402712b7a469189cfea5ec69cdcadcb32b22aaf1ea62777ab925c3d8470175")
{
    private const string Project = "/installation/pom.xml";
    private const string Libraries = "/installation/libraries";

    /// <summary>The oldest Java the libraries of Kiota support.</summary>
    internal const string Oldest = "8";

    /// <summary>Has Maven compile a copy of the repository, then runs that program of it (<c>com.acme.checkout.Refunds</c>).</summary>
    internal async Task<ProcessRun> CallAsync(DirectoryInfo repository, string program, CancellationToken token)
    {
        var copy = await CopiedAsync(repository, token);
        var compiled = await RunAsync(["sh", "-c", "cp " + Project + " " + copy + " && mvn --batch-mode --quiet --offline --file " + copy + "/pom.xml compile"], token);
        return compiled.ExitCode == 0 ? await RunInAsync(copy, ["java", "-cp", "target/classes:" + Libraries + "/*", program], token) : compiled;
    }

    /// <summary>The project, with a program of its own: Maven downloads its compiler only when there is something to compile.</summary>
    protected override IEnumerable<(byte[] Content, string Place)> InstallationFiles() =>
    [
        (Encoding.UTF8.GetBytes(Declared()), Project),
        ("class Installation { }\n"u8.ToArray(), "/installation/src/main/java/Installation.java"),
    ];

    /// <summary>
    /// Maven asks again by itself, a little later each time, what Maven Central refuses for a moment: seven times, not three. It gives up on
    /// an answer that says nothing for a minute, not half an hour.
    /// </summary>
    protected override string[] Installation() =>
        ["mvn", "--batch-mode", "--quiet", "-Daether.connector.http.retryHandler.count=7", "-Daether.connector.requestTimeout=60000",
            "--file", Project, "compile", "dependency:copy-dependencies", "-DoutputDirectory=" + Libraries];

    /// <summary>The <c>pom.xml</c> of the project: the packages Kiota lists, and the plugins of Maven, each at one version.</summary>
    private static string Declared()
    {
        XNamespace pom = "http://maven.apache.org/POM/4.0.0";
        XElement Named(string element, string group, string artifact, string version) =>
            new(pom + element, new XElement(pom + "groupId", group), new XElement(pom + "artifactId", artifact), new XElement(pom + "version", version));
        var packages = new PinnedKiota().PackagesOf(ClientLanguage.Java).Select(package => Named("dependency", package.Name.Split(':')[0], package.Name.Split(':')[1], package.Version));
        var plugins = new[] { ("maven-resources-plugin", "3.3.1"), ("maven-compiler-plugin", "3.14.1"), ("maven-dependency-plugin", "3.9.0") }
            .Select(plugin => Named("plugin", "org.apache.maven.plugins", plugin.Item1, plugin.Item2));
        var project = Named("project", "com.acme", "checkout", "1.0.0");
        project.AddFirst(new XElement(pom + "modelVersion", "4.0.0"));
        project.Add(
            new XElement(pom + "properties", new XElement(pom + "maven.compiler.source", "1." + Oldest), new XElement(pom + "maven.compiler.target", "1." + Oldest), new XElement(pom + "project.build.sourceEncoding", "UTF-8")),
            new XElement(pom + "dependencies", packages),
            new XElement(pom + "build", new XElement(pom + "plugins", plugins)));
        return project.ToString();
    }
}
