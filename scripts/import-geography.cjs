const fs=require('node:fs'),zlib=require('node:zlib'),crypto=require('node:crypto');
const [source,target]=process.argv.slice(2);
if(!source||!target)throw Error('Uso: node import-geography.cjs catalog.json.gz output.json');
const bytes=fs.readFileSync(source);
const expected='d748ee4faf6c8bda6c9f7f30e9126b14cb9e5fb0b6c187162a083e715479475d';
if(crypto.createHash('sha256').update(bytes).digest('hex')!==expected)throw Error('SHA-256 del catálogo incorrecto');
const raw=JSON.parse(zlib.gunzipSync(bytes));const countries=Array.isArray(raw)?raw:raw.countries;
if(!Array.isArray(countries)||countries.length<240)throw Error('Formato de países inesperado');
const co={AMA:'Amazonas',ANT:'Antioquia',ARA:'Arauca',ATL:'Atlántico',BOL:'Bolívar',BOY:'Boyacá',CAL:'Caldas',CAQ:'Caquetá',CAS:'Casanare',CAU:'Cauca',CES:'Cesar',CHO:'Chocó',COR:'Córdoba',CUN:'Cundinamarca',DC:'Bogotá D.C.',GUA:'Guainía',GUV:'Guaviare',HUI:'Huila',LAG:'La Guajira',MAG:'Magdalena',MET:'Meta',NAR:'Nariño',NSA:'Norte de Santander',PUT:'Putumayo',QUI:'Quindío',RIS:'Risaralda',SAP:'San Andrés y Providencia',SAN:'Santander',SUC:'Sucre',TOL:'Tolima',VAC:'Valle del Cauca',VAU:'Vaupés',VID:'Vichada'};
const out=Object.create(null);let count=0;
function names(cities){if(!Array.isArray(cities))return [];return [...new Set(cities.map(c=>typeof c==='string'?c:c.name).filter(n=>typeof n==='string'&&n.trim()&&n.trim().length<=100).map(n=>n.trim().normalize('NFC')))].sort((a,b)=>a.localeCompare(b,'es'));}
for(const country of countries){const code=String(country.iso2??country.isoCode??'').toUpperCase();if(!/^[A-Z]{2}$/.test(code))continue;const regions=Object.create(null);for(const state of country.states??[]){const sc=String(state.state_code??state.iso2??state.isoCode??'').replace(/^CO-/,'');const name=(code==='CO'?co[sc]??state.name:state.name)?.trim().normalize('NFC');if(!name||name.length>100)continue;const cities=names(state.cities);regions[name]=[...new Set([...(regions[name]??[]),...cities])];count+=cities.length;}
if(Object.keys(regions).length===0)regions['']=names(country.cities);out[code]=regions;}
if(count<100000||!out.CO?.['Atlántico']?.includes('Barranquilla'))throw Error('Catálogo incompleto o estructura inesperada: no se genera salida');
fs.mkdirSync(require('node:path').dirname(target),{recursive:true});fs.writeFileSync(target,JSON.stringify(out),'utf8');console.log(`Catalogo importado: ${Object.keys(out).length} paises, ${count} ciudades en regiones.`);
