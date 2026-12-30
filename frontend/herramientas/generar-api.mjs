import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import {
  cpSync,
  existsSync,
  mkdirSync,
  mkdtempSync,
  readFileSync,
  rmSync,
  writeFileSync,
} from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';

const version = '7.15.0';
const sha = '4da1a7cdb78c3a43b1eab0648891135e8c3547d2eedba0dd69daf377f865f366';
const generador = resolve(process.env.OPENAPI_JAR || '.cache/openapi-' + version + '.jar');
if (!existsSync(generador)) {
  const url =
    'https://repo.maven.apache.org/maven2/org/openapitools/openapi-generator-cli/' +
    version +
    '/openapi-generator-cli-' +
    version +
    '.jar';
  const descarga = await fetch(url);
  if (!descarga.ok) throw Error('No se pudo descargar OpenAPI Generator. Define OPENAPI_JAR.');
  mkdirSync('.cache', { recursive: true });
  writeFileSync(generador, Buffer.from(await descarga.arrayBuffer()));
}
if (createHash('sha256').update(readFileSync(generador)).digest('hex') !== sha)
  throw Error('Verifica la versión e integridad del generador.');

const temporal = mkdtempSync(join(tmpdir(), 'gestion360-api-'));
const plantillas = join(temporal, 'typescript-angular');
const salida = join(temporal, 'cliente');
const destino = 'src/app/nucleo/api';
const contrato = process.argv[2] || 'openapi/gestion360.json';
function plantilla(nombre, ajustar) {
  const ruta = join(plantillas, nombre + '.mustache');
  writeFileSync(ruta, ajustar(readFileSync(ruta, 'utf8')));
}
try {
  execFileSync('java', [
    '-jar',
    generador,
    'author',
    'template',
    '-g',
    'typescript-angular',
    '-o',
    plantillas,
  ]);
  // Se ajustan las plantillas del generador, nunca el código resultante.
  plantilla('index', (t) => t.replace(/^.*api\.module.*$/gm, ''));
  plantilla(
    'modelGenericAdditionalProperties',
    () => '{{#additionalPropertiesType}}  [key: string]: unknown;\n{{/additionalPropertiesType}}',
  );
  plantilla('api.base.service', (t) =>
    t
      .replace(/\bany\b/g, 'unknown')
      .replaceAll('value[k]', '(value as Record<string, unknown>)[k]')
      .replace(
        '}]`, (value as Record<string, unknown>)[k]',
        '}]`, String((value as Record<string, unknown>)[k])',
      )
      .replace('httpParams.append(key, value)', 'httpParams.append(key, String(value))'),
  );
  plantilla('api.service', (t) =>
    t
      .replaceAll('{{^returnType}}any', '{{^returnType}}void')
      .replace("observe: any = 'body'", "observe: 'body' | 'response' | 'events' = 'body'")
      .replace('Observable<any>', 'Observable<unknown>')
      .replace('observe: observe,', "observe: observe as 'body',")
      .replace('responseType: <any>responseType_', "responseType: responseType_ as 'json'")
      .replace('{ append(param: string, value: any): any; }', 'FormData | HttpParams')
      .replace(
        /localVarFormParams = localVarFormParams\.append\(([^\n]+)\) as any \|\| localVarFormParams;/g,
        'if (localVarFormParams instanceof FormData) localVarFormParams.append($1);\n            else throw new Error("Se esperaba multipart/form-data.");',
      )
      .replaceAll('<any>', ''),
  );
  execFileSync(
    'java',
    [
      '-jar',
      generador,
      'generate',
      '-i',
      contrato,
      '-g',
      'typescript-angular',
      '-t',
      plantillas,
      '-o',
      salida,
      '--additional-properties=ngVersion=22.3.4,useSingleRequestParameter=true,providedIn=root',
    ],
    { stdio: 'inherit' },
  );
  if (!existsSync(join(salida, 'api/auth.service.ts')))
    throw Error('Contrato de Gestión360 incompleto.');
  rmSync(destino, { recursive: true, force: true });
  cpSync(salida, destino, {
    recursive: true,
    filter: (ruta) =>
      !ruta.includes('.openapi-generator') && !/(api\.module\.ts|git_push\.sh|README\.md)$/.test(ruta),
  });
} finally {
  rmSync(temporal, { recursive: true, force: true });
}
