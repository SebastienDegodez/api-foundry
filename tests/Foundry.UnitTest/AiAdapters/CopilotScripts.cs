namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// The harmless executables that stand for Copilot CLI in its tests, written in a folder of their own: no Copilot, no
/// network, no file written. Each script stands for one behaviour of the real executable.
/// </summary>
internal sealed class CopilotScripts : IDisposable
{
    private static readonly Dictionary<string, string> Sources = new()
    {
        ["answers"] = """
            echo 'Sure, here are the values:'
            echo '{"1": 12.50, "2": "Millefeuille", "3": {"nested": true}, "4": true}'
            echo 'Hope it helps.'
            """,
        // The value of gap 1 is how many arguments it received, gap 2 its arguments but for its prompt text.
        ["arguments"] = """
            case "$1" in --prompt=*) prompt=yes ;; *) prompt=no ;; esac
            printf '{"1": %s, "2": "%s %s %s %s %s %s"}\n' "$#" "$prompt" "$2" "$3" "$4" "$5" "$6"
            """,
        ["environment"] = """
            printf '{"1": "%s"}\n' "$(env | cut -d= -f1 | sort | tr '\n' ' ')"
            """,
        ["escapes"] = """
            ( sleep 20 & )
            echo '{"1": 12.50}'
            """,
        ["fails"] = """
            echo '{"1": 12.50}'
            exit 3
            """,
        ["flood"] = """
            while :; do echo '{"1": 12.50, "padding": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"}'; done
            """,
        ["huge"] = """
            echo '{"1": 1e999999999, "2": 12.50, "3": 1e-999999999}'
            """,
        ["lingers"] = """
            sleep 30 &
            echo '{"1": 12.50}'
            sleep 0.3
            """,
        ["overflow"] = """
            echo '{"1": 1e99999999999, "2": 12.50}'
            """,
        ["prose"] = """
            echo 'I cannot help with that.'
            """,
        ["skilled"] = """
            case "$1" in
              *"<<< skill acme-contract-numbers: Contract numbers"*"CT-AAAA-NNNNNN"*">>>"*"The fields:"*)
                echo '{"1": {"value": "CT-2026-000123", "skill": "acme-contract-numbers"}, "2": {"value": 7, "skill": "invented"}, "3": {"value": true, "skill": 42}}' ;;
              *) echo 'no skill in the prompt' ; exit 3 ;;
            esac
            """,
        // Tells it runs (a marker in COPILOT_HOME), then waits to be released by another file there.
        ["holds"] = """
            touch "$COPILOT_HOME/started"
            while [ ! -e "$COPILOT_HOME/release" ]; do sleep 0.1; done
            echo '{"1": 12.50}'
            """,
        // As "holds", and tells its process id first.
        ["holdsWithPid"] = """
            echo $$ > "$COPILOT_HOME/pid"
            touch "$COPILOT_HOME/started"
            while [ ! -e "$COPILOT_HOME/release" ]; do sleep 0.1; done
            echo '{"1": 12.50}'
            """,
        // Leaves a process behind that writes a blank every 0.4 s for 16 s, holding the output open.
        ["drips"] = """
            echo '{"1": 12.50}'
            ( i=0; while [ $i -lt 40 ]; do printf ' '; sleep 0.4; i=$((i+1)); done ) &
            """,
        // Tells it runs, then marks its end after a pause: the marker never appears when its process was killed.
        ["marksItsEnd"] = """
            touch "$COPILOT_HOME/started"
            sleep 2
            touch "$COPILOT_HOME/finished"
            echo '{"1": 12.50}'
            """,
        ["slow"] = """
            sleep 30
            echo '{"1": 12.50}'
            """,
    };

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-copilot-scripts-").FullName;

    internal CopilotScripts()
    {
        foreach (var (name, source) in Sources)
        {
            var file = System.IO.Path.Combine(folder, name);
            File.WriteAllText(file, "#!/bin/sh\n" + source + "\n");
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            }
        }
    }

    internal string Folder => folder;

    /// <summary>The absolute path of the script of this name.</summary>
    internal string Path(string name) => System.IO.Path.Combine(folder, name);

    public void Dispose() => Directory.Delete(folder, recursive: true);
}
