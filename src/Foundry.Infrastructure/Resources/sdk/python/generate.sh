dotnet kiota generate -l {{Language}} -d "$expected/$CONTRACT" -o "$expected/$GENERATED" \
  -c {{ClassName}} -n {{Namespace}} --clean-output --exclude-backward-compatible || status=$?
# Python wants this import before any other, and Kiota sorts it among them: put first, as API Foundry does.
future='from __future__ import annotations'
{ grep -rlxZ --include='*.py' "$future" "$expected/$GENERATED" || true; } | xargs -0r sed -i -e "1i $future" -e "/^$future\$/d"
