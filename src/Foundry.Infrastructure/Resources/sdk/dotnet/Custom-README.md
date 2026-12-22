# Custom

Your own code for the client of {{Api|line}}: extensions, partial classes, handlers, helpers. It lives in the namespace
`{{Project}}` like the generated client and is built with it.

Never edit `../Generated/`: API Foundry rewrites it as a whole each time it regenerates the client from a new version of
the contract, and the CI refuses a change made there by hand. What you write here is yours and is never touched.
