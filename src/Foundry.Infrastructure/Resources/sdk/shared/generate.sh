dotnet kiota generate -l {{Language}} -d "$expected/$CONTRACT" -o "$expected/$GENERATED" \
  -c {{ClassName}} -n {{Namespace}} --clean-output --exclude-backward-compatible || status=$?
