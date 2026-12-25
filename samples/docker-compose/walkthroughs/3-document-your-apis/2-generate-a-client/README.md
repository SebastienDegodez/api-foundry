# 3.2 · Generate the client of an API

The page of an API also gives the command that writes its .NET client. The code goes in the repository of the developer
and calls the mock first, so they start before the real API is ready.

```bash
bash samples/docker-compose/walkthroughs/3-document-your-apis/2-generate-a-client/play.sh
```

## 1. Start the stack

The script starts Foundry, Keycloak and Microcks if they are not up.

## 2. Copy the command

Sign in as `karim` (password `karim-password`), open **Catalogue**, click **Operations** on the card
`Underwriting cases`, then the tab **SDK**. Click **Copy the command**.

## 3. Generate the client

The script runs this command in a container, in the folder `samples/docker-compose/out` that plays the repository of the
developer. The first run builds the container.

## 4. Look at the code

`UnderwritingCasesClient.cs` is the entry point. Each operation has its builder and each schema its class. The file
`kiota-lock.json` keeps the version of the contract: the same command gives the same code.

## Good to know

- `--ops createUnderwritingCase` generates only the operations you call.
- Python and Java have their command too, once Kiota is proved in them: a released image carries that proof. The image
  this sample builds from the code carries none, so their cards say « not proved ».
