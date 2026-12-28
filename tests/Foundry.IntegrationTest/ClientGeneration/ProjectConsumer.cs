using System.Text;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The project of a person who adds the client Kiota generated to it (<see cref="ClientConsumer"/>), in a language whose client
/// Foundry has not called yet: the project is started, the packages are added to it once by the very command Foundry gives, then
/// each client is put in a copy of it and checked as that language does, compiled or loaded whole.
/// </summary>
public abstract class ProjectConsumer(string image, ClientLanguage language) : ClientConsumer(image)
{
    private const string Project = "/project";

    internal ClientLanguage Language { get; } = language;

    /// <summary>The oldest version of the language the packages of Kiota accept, as Foundry says it; none when they do not say.</summary>
    internal abstract string? Oldest { get; }

    /// <summary>The command that adds the packages, as Foundry gives it: <c>go get github.com/microsoft/kiota-abstractions-go@v1.12.4</c>.</summary>
    internal string Command => string.Join(' ', Packages().Prepend(Manager));

    /// <summary>The command of the package manager: <c>npm install</c>.</summary>
    protected abstract string Manager { get; }

    /// <summary>What stands between a package and its version.</summary>
    protected abstract char Mark { get; }

    /// <summary>The files a project of that language starts with, by their name.</summary>
    protected abstract IReadOnlyDictionary<string, string> Started { get; }

    /// <summary>What the machine needs before the packages; nothing by default.</summary>
    protected virtual string Prepared => "true";

    /// <summary>The command that compiles the client in the folder « $1 », or loads all of it.</summary>
    protected abstract string Check { get; }

    /// <summary>Compiles, or loads, the client of that folder of the repository, in a project that has the packages; nothing of its contract may have run (<c>hostile-witness</c>).</summary>
    internal async Task<ProcessRun> CheckAsync(DirectoryInfo repository, string folder, CancellationToken token)
    {
        var copy = await CopiedAsync(repository, token);
        return await RunInAsync(copy, ["sh", "-c", "cp -r " + Project + "/. . && " + Check + " && ! test -e hostile-witness", "check", folder], token);
    }

    protected sealed override IEnumerable<(byte[] Content, string Place)> InstallationFiles() =>
        Started.Select(file => (Encoding.UTF8.GetBytes(file.Value), Project + "/" + file.Key));

    protected sealed override string[] Installation() => ["sh", "-c", "mkdir -p " + Project + " && cd " + Project + " && " + Prepared + " && " + Command];

    private IEnumerable<string> Packages() => new PinnedKiota().PackagesOf(Language).Select(package => package.Name + Mark + package.Version);
}

/// <summary>A strict TypeScript project of modules, as <c>tsc --init</c> starts one, the types of the packages themselves left out.</summary>
public sealed class TypeScriptConsumer() : ProjectConsumer("node:22-slim@sha256:c88745c2d38bc82ba20d2bdfdb18423b1d2b8968dbcfc6dbae140044ed14b31e", ClientLanguage.TypeScript)
{
    internal override string? Oldest => null;

    protected override string Manager => "npm install";

    protected override char Mark => '@';

    protected override IReadOnlyDictionary<string, string> Started { get; } = new Dictionary<string, string>
    {
        ["package.json"] = """{ "name": "checkout", "private": true, "type": "module" }""",
        ["tsconfig.json"] = """{ "compilerOptions": { "strict": true, "module": "nodenext", "target": "es2022", "types": ["node"], "skipLibCheck": true, "noEmit": true, "rootDir": "src" }, "include": ["src"] }""",
    };

    protected override string Prepared => "npm install --save-dev --save-exact typescript@7.1.2 @types/node@22.19.1";

    protected override string Check => "npx --no-install tsc --project . --listFilesOnly | grep -q \"/$1/\" && npx --no-install tsc --project .";
}

/// <summary>A Go module: its <c>go.mod</c> is the one the command reads to name the client.</summary>
public sealed class GoConsumer() : ProjectConsumer("golang:" + Release + "@sha256:32e4116251cf38ec753a68834050bf4c973d3fd6678ffc02a0d932d1bcd4b0f3", ClientLanguage.Go)
{
    private const string Release = "1.26";

    /// <summary>The <c>go.mod</c> of the project.</summary>
    internal const string Module = "module github.com/acme/checkout\n\ngo " + Release + "\n";

    internal override string Oldest => "Go " + Release;

    protected override string Manager => "go get";

    protected override char Mark => '@';

    protected override IReadOnlyDictionary<string, string> Started { get; } = new Dictionary<string, string> { ["go.mod"] = Module };

    protected override string Check => "go vet \"./$1/...\" && go build \"./$1/...\"";
}

/// <summary>A PHP project whose Composer loads <c>Generated\</c> from <c>generated/</c>, and refuses a package the oldest PHP cannot run.</summary>
public sealed class PhpConsumer() : ProjectConsumer("composer:2@sha256:e9b7acaf51666397cca0df2e570b7e1bf01a3bb8154737244025b6e215baaa0e", ClientLanguage.Php)
{
    private const string Release = "8.2";

    internal override string Oldest => "PHP " + Release;

    protected override string Manager => "composer require";

    protected override char Mark => ':';

    protected override IReadOnlyDictionary<string, string> Started { get; } = new Dictionary<string, string>
    {
        ["composer.json"] = """{ "name": "acme/checkout", "autoload": { "psr-4": { "Generated\\": "generated/" } }, "config": { "platform": { "php": "8.2.0" }, "allow-plugins": false } }""",
        ["load.php"] = """
            <?php
            require 'vendor/autoload.php';
            $loaded = 0;
            foreach (new RecursiveIteratorIterator(new RecursiveDirectoryIterator($argv[1], FilesystemIterator::SKIP_DOTS)) as $file) {
                if ($file->getExtension() !== 'php') {
                    continue;
                }
                $type = 'Generated' . str_replace('/', '\\', substr($file->getPathname(), strlen('generated'), -strlen('.php')));
                if (!class_exists($type) && !interface_exists($type)) {
                    fwrite(STDERR, "$type is not loaded\n");
                    exit(1);
                }
                $loaded++;
            }
            exit($loaded > 0 ? 0 : 1);
            """,
    };

    protected override string Check => "php load.php \"$1\"";
}

/// <summary>A Ruby project: each file of the client is required, its class read as Ruby writes it.</summary>
public sealed class RubyConsumer() : ProjectConsumer("ruby:" + Release + "-slim@sha256:235852a5d3529a82660db16a96a8fb0360674bda461c2a031ade70a390da2039", ClientLanguage.Ruby)
{
    private const string Release = "3.3";

    internal override string Oldest => "Ruby " + Release;

    protected override string Manager => "gem install";

    protected override char Mark => ':';

    protected override IReadOnlyDictionary<string, string> Started { get; } = new Dictionary<string, string>
    {
        ["load.rb"] = """
            files = Dir[File.join(ARGV[0], '**', '*.rb')].sort
            files.each { |file| require File.expand_path(file) }
            exit(files.empty? ? 1 : 0)
            """,
    };

    protected override string Check => "ruby load.rb \"$1\"";
}

/// <summary>A Dart package, analysed whole: an error or a warning fails it.</summary>
public sealed class DartConsumer() : ProjectConsumer("dart:" + Release + "@sha256:9db24325a8df958f4aa64e0880d8254ba304602c1d85ecee326b2c576883cc3a", ClientLanguage.Dart)
{
    private const string Release = "3.9";

    internal override string Oldest => "Dart " + Release;

    protected override string Manager => "dart pub add";

    protected override char Mark => ':';

    protected override IReadOnlyDictionary<string, string> Started { get; } = new Dictionary<string, string>
    {
        ["pubspec.yaml"] = "name: checkout\npublish_to: none\nenvironment:\n  sdk: ^" + Release + ".0\n",
    };

    protected override string Check => "dart analyze \"$1\"";
}
