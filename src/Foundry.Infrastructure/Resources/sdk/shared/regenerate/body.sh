echo "Le contrat \`$API\` \`$VERSION\` est en vigueur : \`$contract\`."
echo
echo "- \`$GENERATED/\` et \`kiota-lock.json\` : ce que Kiota écrit depuis ce contrat."
echo "- \`$CONTRACT\` : ce contrat, pointé sur son mock. \`$MANIFEST\` : sa version, son dépôt et son commit."
echo "$line"
echo "- \`$PROJECT\` : cette version. \`$CHANGELOG\` : son entrée, déduite des changements du contrat depuis la branche par défaut. Relisez les deux : ce que vous y écrivez sur cette branche est gardé."
echo "- Rien d'autre n'a changé. Si le contrat casse le code de l'équipe, la CI de cette PR nomme les fichiers : corrigez-les sur cette branche, une prochaine régénération garde vos commits."
