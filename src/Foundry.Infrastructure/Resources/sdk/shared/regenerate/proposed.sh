for file in "$PROJECT" "$CHANGELOG" "$MANIFEST"; do
  if git cat-file -e "refs/remotes/origin/$BRANCH:$file" 2> /dev/null; then
    mkdir -p "{{WorkFolder}}/proposed/$(dirname "$file")"
    git cat-file blob "refs/remotes/origin/$BRANCH:$file" > "{{WorkFolder}}/proposed/$file"
  fi
done
