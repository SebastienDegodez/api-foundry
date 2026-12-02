import { defineConfig } from 'vite';
import { svelte } from '@sveltejs/vite-plugin-svelte';

// One ES module, served by foundry-app next to index.html: it defines the
// custom element <microcks-foundry> (PRD E5.6), its styles inside its shadow
// root so that a host page (Microcks) keeps its own.
export default defineConfig({
  plugins: [svelte({ compilerOptions: { customElement: true } })],
  build: {
    outDir: '../../../target/classes/META-INF/resources/component',
    emptyOutDir: true,
    minify: true,
    lib: {
      entry: 'src/main.js',
      formats: ['es'],
      fileName: () => 'microcks-foundry.js'
    }
  },
  test: {
    include: ['src/**/*.test.js'],
    environment: 'node'
  }
});
