# custom

Your own code for the client of {{Api|line}}: helpers, interceptors, classes built on the generated ones. It is the package
`{{Project}}.custom`, installed with the client.

Never edit `../generated/`: API Foundry rewrites it as a whole each time it regenerates the client from a new version of
the contract, and the CI refuses a change made there by hand. What you write here is yours and is never touched.
