mkdir -p "{{WorkFolder}}/foundry-cli"
cd "{{WorkFolder}}/foundry-cli"
binary="foundry-cli-$FOUNDRY_CLI_VERSION-linux-amd64"
release="https://github.com/SebastienDegodez/api-foundry/releases/download/v$FOUNDRY_CLI_VERSION"
curl --fail --silent --show-error --location --proto '=https' --retry 3 --remote-name-all "$release/$binary" "$release/$binary.sha256"
sha256sum --check "$binary.sha256"
install -m 755 "$binary" foundry
