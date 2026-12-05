import sys
import tempfile
from pathlib import Path
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import inventory  # noqa: E402
import routes2openapi  # noqa: E402

RESOURCE = '''package io.github.qa.foundry.app.traffic;

import jakarta.ws.rs.Path;

@Path("/api/things")
@Produces(MediaType.APPLICATION_JSON)
public class ThingResource {
   @GET
   public ThingView list() {
      return null;
   }

   @POST
   @Path("/{id}/done")
   @Consumes(MediaType.APPLICATION_JSON)
   public ThingView done(@PathParam("id") String id, @QueryParam("force") String force,
         DoneRequest request) {
      return null;
   }

   @ServerExceptionMapper
   public Response mapped(Exception e) {
      return null;
   }
}
'''


def write(root, relative, text=""):
    path = root / relative
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


class InventoryTest(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.root = Path(self.directory.name)
        base = "io/github/qa/foundry"
        write(self.root, f"foundry-domain/src/main/java/{base}/domain/traffic/Divergence.java")
        write(self.root, f"foundry-domain/src/main/java/{base}/domain/shared/Language.java")
        write(self.root, f"foundry-application/src/main/java/{base}/application/traffic/Import.java")
        write(self.root, "foundry-application/src/test/resources/feature/har-import/har-import.feature")
        write(self.root, "foundry-application/src/test/resources/feature/mystery/mystery.feature")
        write(self.root, f"foundry-app/src/main/java/{base}/app/traffic/ThingResource.java", RESOURCE)
        write(self.root, "foundry-app/src/main/webui/src/screens/Divergences.svelte")
        write(self.root, "foundry-app/src/main/webui/src/screens/shell/Search.svelte")

    def tearDown(self):
        self.directory.cleanup()

    def test_counts_classes_per_context(self):
        self.assertEqual({"traffic": ["Divergence"], "shared": ["Language"]},
                         inventory.classes(self.root, "domain", "foundry-domain"))

    def test_lists_routes_and_ignores_exception_mappers(self):
        found = inventory.routes(self.root)["traffic"]
        self.assertEqual([("GET", "/api/things"), ("POST", "/api/things/{id}/done")],
                         [(verb, path) for verb, path, *_ in found])
        self.assertEqual(("application/json",), found[0][2])
        self.assertEqual(("application/json",), found[1][3])

    def test_attributes_features_and_screens(self):
        self.assertEqual({"traffic": [("har-import", ["har-import.feature"])],
                          "unassigned": [("mystery", ["mystery.feature"])]}, inventory.features(self.root))
        self.assertEqual({"traffic": ["Divergences.svelte"], "shared": ["shell/Search.svelte"]},
                         inventory.screens(self.root))

    def test_renders_a_checklist_with_a_summary_table(self):
        text = inventory.render(self.root)
        self.assertIn("| traffic | 1 | 1 | 1 | 1 | 2 | 1 |", text)
        self.assertIn("- [ ] `POST /api/things/{id}/done`", text)
        self.assertIn("- [ ] `har-import` (har-import.feature)", text)
        self.assertIn("- [ ] `shell/Search.svelte`", text)

    def test_openapi_has_params_and_body(self):
        document = routes2openapi.build(self.root)
        post = document["paths"]["/api/things/{id}/done"]["post"]
        self.assertEqual([("id", "path"), ("force", "query")], [(p["name"], p["in"]) for p in post["parameters"]])
        self.assertEqual("DoneRequest", post["requestBody"]["content"]["application/json"]["schema"]["x-java-type"])
        self.assertIn("get", document["paths"]["/api/things"])
        self.assertIn('name: "id"', "\n".join(routes2openapi.dump(document)))


if __name__ == "__main__":
    unittest.main()
