// Compiles Styles/custom.scss, Bootstrap's Sass with Mortar's colours, the way Bootstrap builds its own CSS:
// Sass, then PostCSS for the `--bs-` prefix of the custom properties and the vendor prefixes, then Lightning CSS
// to minify. Run it from src/Mortar.Web with `npm run css`; `npm run css:check` writes nothing and fails when
// the committed files are not what the sources give.

import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import * as sass from 'sass'
import postcss from 'postcss'
import prefixCustomProperties from 'postcss-prefix-custom-properties'
import autoprefixer from 'autoprefixer'
import browserslist from 'browserslist'
import { transform, browserslistToTargets, Features } from 'lightningcss'

const projectDirectory = path.dirname(path.dirname(fileURLToPath(import.meta.url)))
const modulesDirectory = path.join(projectDirectory, 'node_modules')
const source = path.join(projectDirectory, 'Styles', 'custom.scss')
const outputDirectory = path.join(projectDirectory, 'wwwroot', 'css')
const isCheck = process.argv.includes('--check')

// The browsers Bootstrap supports, from the file its package brings: its floors keep light-dark() as it is written.
const browsers = browserslist(undefined, { path: path.join(modulesDirectory, 'bootstrap') })

// Autoprefixer prefixes `transition` inside the range input's thumb rules because their selector is prefixed;
// the plain declaration is always there too, so Bootstrap drops the prefixed one, and so does this.
const removeRedundantPrefixes = {
  postcssPlugin: 'remove-redundant-prefixes',
  OnceExit(root) {
    root.walkDecls(declaration => {
      if (declaration.prop === '-webkit-transition' || declaration.prop === '-moz-transition') {
        declaration.remove()
      }
    })
  }
}

const compiled = sass.compile(source, { style: 'expanded', loadPaths: [modulesDirectory] })

const prefixed = await postcss([
  prefixCustomProperties({ prefix: 'bs-', ignore: [/^--bs-/] }),
  autoprefixer({ cascade: false, overrideBrowserslist: browsers }),
  removeRedundantPrefixes
]).process(compiled.css, { from: source, map: false })

for (const warning of prefixed.warnings()) {
  console.warn(warning.toString())
}

const minified = transform({
  filename: 'mortar.css',
  code: Buffer.from(prefixed.css),
  minify: true,
  targets: browserslistToTargets(browsers),
  // Never lowered: its stand-in breaks the dark mode that data-bs-theme sets.
  exclude: Features.LightDark
})

// The repository's files have CRLF line endings and end on their last character.
const withRepositoryLineEndings = text => text.replace(/\r\n/g, '\n').trimEnd().replace(/\n/g, '\r\n')

const files = {
  'mortar.css': withRepositoryLineEndings(prefixed.css),
  'mortar.min.css': withRepositoryLineEndings(minified.code.toString())
}

let isStale = false

for (const [name, content] of Object.entries(files)) {
  const file = path.join(outputDirectory, name)

  if (!isCheck) {
    fs.mkdirSync(outputDirectory, { recursive: true })
    fs.writeFileSync(file, content)
    console.log(`${name}: ${(Buffer.byteLength(content) / 1024).toFixed(0)} KB`)
  } else if (!fs.existsSync(file) || fs.readFileSync(file, 'utf8') !== content) {
    console.error(`${name} is not what Styles/custom.scss gives: run "npm run css" and commit the result.`)
    isStale = true
  }
}

if (isStale) {
  process.exit(1)
}

if (isCheck) {
  console.log('The compiled stylesheets are up to date.')
}