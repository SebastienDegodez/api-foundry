# The files of the parent, those of the regeneration replaced, in an index of their own: nothing of the branch is written
# in the folder of this job.
files=("$GENERATED" "$CONTRACT" "$MANIFEST")
released=()
for file in "$PROJECT" "$CHANGELOG"; do
  if [ -e "$file" ]; then
    released+=("$file")
  fi
done
export GIT_INDEX_FILE="{{WorkFolder}}/index"
git read-tree "$parent"
git ls-files -z -- "${files[@]}" | git update-index -z --force-remove --stdin
git add --force --all -- "${files[@]}" "${released[@]}"
tree=$(git write-tree)
unset GIT_INDEX_FILE

case "$OUTCOME,$SDK" in
  upToDate,*)
    sdk="celle de la branche par défaut"
    line="- Version du SDK : $sdk."
    ;;
  *,)
    sdk="version gérée par l'équipe"
    line="- Version du SDK : gérée par l'équipe, \`$CHANGELOG\` dit laquelle monter."
    ;;
  *)
    sdk=$SDK
    line="- Version du SDK : \`$PREVIOUS_SDK\` → \`$SDK\`."
    ;;
esac
