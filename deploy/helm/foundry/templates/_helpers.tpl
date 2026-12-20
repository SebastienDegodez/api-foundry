{{/* Name of every resource: the release name, with the chart name when it lacks it. */}}
{{- define "foundry.fullname" -}}
{{- if contains .Chart.Name .Release.Name -}}
{{- .Release.Name | trunc 63 | trimSuffix "-" -}}
{{- else -}}
{{- printf "%s-%s" .Release.Name .Chart.Name | trunc 63 | trimSuffix "-" -}}
{{- end -}}
{{- end -}}

{{- define "foundry.selectorLabels" -}}
app.kubernetes.io/name: {{ .Chart.Name }}
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end -}}

{{- define "foundry.labels" -}}
{{ include "foundry.selectorLabels" . }}
app.kubernetes.io/version: {{ .Values.image.tag | default .Chart.AppVersion | quote }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
helm.sh/chart: {{ printf "%s-%s" .Chart.Name .Chart.Version }}
{{- end -}}

{{/* Directory where the GitHub App key of the existing Secret is mounted. */}}
{{- define "foundry.githubAppKeyDir" -}}
/var/run/secrets/foundry/github-app
{{- end -}}

{{/* Directory where the private key of the browser session's client, from the existing Secret, is mounted. */}}
{{- define "foundry.browserSessionKeyDir" -}}
/var/run/secrets/foundry/browser-session
{{- end -}}

{{/* Directory where the TLS certificate and key of the existing Secret are mounted. */}}
{{- define "foundry.tlsDir" -}}
/var/run/secrets/foundry/tls
{{- end -}}

{{/* Directory where the Azure DevOps token of the existing Secret is mounted. */}}
{{- define "foundry.azureDevOpsTokenDir" -}}
/var/run/secrets/foundry/azure-devops
{{- end -}}

{{/* Directory where the Microcks service account's client secret of the existing Secret is mounted. */}}
{{- define "foundry.microcksSecretDir" -}}
/var/run/secrets/foundry/microcks
{{- end -}}

{{/* Directory where the team tokens file of the existing Secret is mounted. */}}
{{- define "foundry.trafficTokensDir" -}}
/var/run/secrets/foundry/traffic
{{- end -}}

{{/* Directory where the key of the OpenAI-compatible endpoint is mounted. */}}
{{- define "foundry.openAiKeyDir" -}}
/var/run/secrets/foundry/openai
{{- end -}}

{{/* Directory where the team spaces volume is mounted. */}}
{{- define "foundry.teamSpacesDir" -}}
/var/lib/foundry/team-spaces
{{- end -}}

{{- define "foundry.decisionsDir" -}}
/var/lib/foundry/decisions
{{- end -}}

{{/* Directory where the volume of the SQLite database of the state is mounted (storage.mode sqlite). */}}
{{- define "foundry.stateDir" -}}
/var/lib/foundry/state
{{- end -}}

{{/* The SQLite database of the state, on storage.sqlite.volume. */}}
{{- define "foundry.sqliteDatabase" -}}
{{ include "foundry.stateDir" . }}/foundry.db
{{- end -}}

{{/* Whether the instance keeps its state in SQLite; refuses what the SQLite mode cannot run with. */}}
{{- define "foundry.sqlite" -}}
{{- if eq .Values.storage.mode "sqlite" -}}
{{- if gt (int .Values.replicaCount) 1 -}}
{{- fail "storage.mode sqlite : une seule réplique (replicaCount: 1) ; choisir postgresql pour plusieurs répliques" -}}
{{- end -}}
{{- if not (dig "persistentVolumeClaim" "claimName" "" .Values.storage.sqlite.volume) -}}
{{- fail "storage.sqlite.volume is required when storage.mode is sqlite: the schema Job and Foundry share the database, so name a ReadWriteOnce persistentVolumeClaim of its own (persistentVolumeClaim.claimName), never an emptyDir the Job would fill for nobody" -}}
{{- end -}}
true
{{- end -}}
{{- end -}}

{{/* Directory where the connection Secret of the PostgreSQL database is mounted read-only (storage.mode postgresql). */}}
{{- define "foundry.postgresqlSecretDir" -}}
/var/run/secrets/foundry/postgresql
{{- end -}}

{{/* The file of the connection URI in that directory: the path Foundry and the schema Job are given, never the URI. */}}
{{- define "foundry.postgresqlConnectionFile" -}}
{{ include "foundry.postgresqlSecretDir" . }}/connection-uri
{{- end -}}

{{/* Whether the instance keeps its state in PostgreSQL; refuses the mode without its connection Secret. */}}
{{- define "foundry.postgresql" -}}
{{- if eq .Values.storage.mode "postgresql" -}}
{{- if not .Values.storage.postgresql.connectionSecret.name -}}
{{- fail "storage.mode postgresql : postgresql.connectionSecret est requis" -}}
{{- end -}}
true
{{- end -}}
{{- end -}}

{{/* The volume of the connection Secret, its key mounted as the file connection-uri, readable by Foundry's group only. */}}
{{- define "foundry.postgresqlSecretVolume" -}}
- name: postgresql
  secret:
    secretName: {{ .Values.storage.postgresql.connectionSecret.name }}
    defaultMode: 0440
    items:
      - key: {{ .Values.storage.postgresql.connectionSecret.key }}
        path: connection-uri
{{- end -}}
