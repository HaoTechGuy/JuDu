import {defineConfig} from 'vite'
export default defineConfig({
  root:'web',base:'./',
  build:{outDir:'../obj/package/web',emptyOutDir:true,target:'chrome118',
    sourcemap:false,chunkSizeWarningLimit:4000,license:{fileName:'licenses.md'}}
})
