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
