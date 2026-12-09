import { readFileSync, mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const [countriesFile, subdivisionsFile, output, ...selectedCountries] = process.argv.slice(2);
if (!countriesFile || !subdivisionsFile || !output ||
    selectedCountries.some(code => !/^[A-Z]{2}$/.test(code))) {
  throw new Error('Uso: node gerar-rankings.mjs iso_3166-1.json iso_3166-2.json pasta-saida [BR US ...]');
}

const countries = JSON.parse(readFileSync(countriesFile, 'utf8'))['3166-1'];
const subdivisions = JSON.parse(readFileSync(subdivisionsFile, 'utf8'))['3166-2'];
const selected = new Set(selectedCountries.length ? selectedCountries : countries.map(item => item.alpha_2));
const knownCountries = new Set(countries.map(item => item.alpha_2));
for (const code of selected) {
  if (!knownCountries.has(code)) throw new Error('País fora do catálogo: ' + code);
}

const ids = new Set();
const schema = 'https://ugs-config-schemas.unity3d.com/v1/leaderboards.schema.json';
mkdirSync(output, { recursive: true });
function create(id) {
  if (ids.has(id)) return;
  ids.add(id);
  const data = { $schema: schema, Name: id, SortOrder: 'desc', UpdateType: 'keepBest' };
  const file = join(output, id + '.lb');
  try {
    writeFileSync(file, JSON.stringify(data, null, 2) + '\n', { flag: 'wx' });
  } catch (error) {
    if (error.code !== 'EEXIST') throw error;
  }
}

create('asteroids-global-v1');
for (const code of selected) create('asteroids-country-' + code.toLowerCase());
for (const item of subdivisions) {
  const match = /^([A-Z]{2})-([A-Z0-9]{1,8})$/.exec(item.code);
  if (match && selected.has(match[1])) create('asteroids-region-' + item.code.toLowerCase());
}
console.log(ids.size + ' configurações de ranking no catálogo selecionado.');

