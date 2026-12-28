# The Kiota the default branch pins, the one the check « Code généré intact » generates with.
kiota=$(jq -er '.tools["microsoft.openapi.kiota"].version' .config/dotnet-tools.json)
dotnet tool install microsoft.openapi.kiota --version "$kiota" --tool-path "{{WorkFolder}}/kiota"
export PATH="{{WorkFolder}}/foundry-cli:{{WorkFolder}}/kiota:$PATH"
