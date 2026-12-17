import js from '@eslint/js'
import globals from 'globals'
export default [
  {ignores:['obj/**','bin/**','release/**','node_modules/**']},
  js.configs.recommended,
  {files:['web/**'],languageOptions:{globals:globals.browser}},
  {files:['tests/**','core/**'],languageOptions:{globals:globals.node}},
  {rules:{'no-unused-vars':['error',{argsIgnorePattern:'^_'}],'no-eval':'error','no-implied-eval':'error','no-new-func':'error','eqeqeq':['error','always',{null:'ignore'}]}}
]
