# The pull requests of this repository, asked as the build identity: the answer is in answer.json, its status in $answered.
pulls="$SYSTEM_COLLECTIONURI$SYSTEM_TEAMPROJECTID/_apis/git/repositories/$BUILD_REPOSITORY_ID/pullrequests"
ask() {
  local method=$1 path=$2
  shift 2
  answered=$(printf 'Authorization: Bearer %s\n' "$SYSTEM_ACCESSTOKEN" \
    | curl --silent --show-error --max-time 60 --header @- --header 'Content-Type: application/json' --header 'X-TFS-FedAuthRedirect: Suppress' \
      --request "$method" --output "{{WorkFolder}}/answer.json" --write-out '%{http_code}' "$@" "$pulls$path")
}
read_pulls() {
  ask GET "$1" --retry 3
  if [ "$answered" != 200 ]; then
    fail "Azure DevOps a répondu $answered à la lecture des PR de ce dépôt : l'identité de build $identity a besoin du droit de lire son code (Read)."
  fi
}
# The pull request still open from the branch, whatever its target: a person may change it, and the default branch may change. Its number
# in $number, empty without one. Several may be open, one for each target: they share the branch, the one to the default branch comes first.
read_open() {
  read_pulls "?searchCriteria.status=active&$branches"
  number=$(jq -r --arg target "$BUILD_SOURCEBRANCH" '.value | (map(select(.targetRefName == $target)) + .)[0].pullRequestId // empty' "$AGENT_TEMPDIRECTORY/answer.json")
}
fail() {
  echo "##vso[task.logissue type=error]$1"
  exit 1
}
# Azure DevOps runs a job as one of these two, whether the project limits the scope of its jobs or not.
collection=$(basename "$SYSTEM_COLLECTIONURI")
identity="« $SYSTEM_TEAMPROJECT Build Service ($collection) » (ou « Project Collection Build Service ($collection) »)"
branches="searchCriteria.sourceRepositoryId=$BUILD_REPOSITORY_ID&searchCriteria.sourceRefName=refs/heads/$BRANCH&api-version=7.1"
# The address of the commits this pipeline makes.
email='build@azure-devops.invalid'
# git, as the build identity: its token is on no command line and in no file.
as_build() {
  GIT_TERMINAL_PROMPT=0 GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=http.extraheader GIT_CONFIG_VALUE_0="Authorization: Bearer $SYSTEM_ACCESSTOKEN" git "$@"
}
