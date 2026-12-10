// Capturas del egreso de 8º para el manual: bloque del egreso, egreso
// registrado, constancia emitida, reporte de egresados, corrección con la
// casilla de nueva firma y ficha de Inspectoría sin salud ni judicial.
//
// Requiere el portal en BASE_URL con la base local y el año 2028 activo (el
// egreso de un alumno de 8º de 2027 sólo se registra cuando el año activo es
// posterior). Uso:
//   node capturar-egreso.mjs
//
// Cada paso comprueba lo que la pantalla debe mostrar; si falta, termina con
// error y no guarda la foto.

import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const BASE = (process.env.BASE_URL ?? 'http://127.0.0.1:5199').replace(/\/$/, '');
const CLAVE = process.env.CLAVE ?? 'Mpaz2027segura';
const SECRETARIA = process.env.USUARIO ?? 'mteresa.lagos@mpaz.cl';
const DIRECCION = process.env.USUARIO_DIRECCION ?? 'directora.fernandez@mpaz.cl';
const INSPECTORIA = process.env.USUARIO_INSPECTORIA ?? 'inspectoria.mendoza@mpaz.cl';
const ALUMNO = Number(process.env.ALUMNO ?? 7);
// Alumno con ficha generada, para la captura de la corrección.
const ALUMNO_CORRECCION = Number(process.env.ALUMNO_CORRECCION ?? 5);

const AQUI = path.dirname(fileURLToPath(import.meta.url));
const SALIDA = path.resolve(AQUI, '..', '..', 'documentacion', 'manual-usuarios', 'capturas');
fs.mkdirSync(SALIDA, { recursive: true });

const navegador = await chromium.launch({ headless: true });
const contexto = await navegador.newContext({
  viewport: { width: 1440, height: 860 },
  locale: 'es-CL',
  deviceScaleFactor: 1,
});
const page = await contexto.newPage();

async function esperar(ms = 900) {
  await page.waitForTimeout(ms);
}

async function entrar(correo) {
  await page.goto(`${BASE}/Cuenta/Login`, { waitUntil: 'domcontentloaded' });
  await page.getByLabel(/correo institucional/i).fill(correo);
  await page.getByLabel(/^contraseña$/i).fill(CLAVE);
  await page.getByRole('button', { name: /ingresar/i }).click();
  await page.waitForLoadState('domcontentloaded');
  await esperar(800);
  if (/Cuenta\/Login/i.test(page.url())) throw new Error(`no entró ${correo}`);
}

async function salir() {
  // Se borran las cookies: cerrar sesión por botón depende de la página actual.
  await contexto.clearCookies();
  await page.goto(`${BASE}/Cuenta/Login`, { waitUntil: 'domcontentloaded' });
  await esperar(600);
}

async function anonimizar() {
  await page.evaluate(() => {
    const RUN = /\b\d{1,2}\.?\d{3}\.?\d{3}-[\dkK]\b/g;
    const CORREO = /[\w.+-]+@[\w.-]+\.\w+/g;
    const NOMBRE = /^[A-ZÁÉÍÓÚÑÜ][A-Za-zÁÉÍÓÚÑÜáéíóúñü.]*(\s+[A-ZÁÉÍÓÚÑÜ][A-Za-zÁÉÍÓÚÑÜáéíóúñü.]*){1,4}$/;
    const columnaNombre = celda => {
      const tabla = celda.closest('table');
      if (!tabla) return false;
      const cabeceras = tabla.querySelectorAll('thead th');
      const indice = [...celda.parentElement.cells].indexOf(celda);
      return /nombre|apoderado|contacto|retiro/i.test(cabeceras[indice]?.innerText ?? '');
    };

    const visitar = nodo => {
      for (const hijo of [...nodo.childNodes]) {
        if (hijo.nodeType === Node.TEXT_NODE) {
          let texto = hijo.nodeValue ?? '';
          const limpio = texto.trim();
          texto = texto.replace(RUN, '12.345.678-9').replace(CORREO, 'apoderado@correo.cl');
          texto = texto.replace(/Javiera\s+Esperanza\s+N(ú|u)ñez(\s+Cáceres)?/gi, 'Estudiante de Prueba');
          const padre = hijo.parentElement;
          if (padre?.tagName === 'TD' && NOMBRE.test(limpio) && columnaNombre(padre)) {
            texto = texto.replace(limpio, 'Apoderado de Prueba');
          }
          hijo.nodeValue = texto;
        } else if (hijo.nodeType === Node.ELEMENT_NODE) {
          visitar(hijo);
        }
      }
    };
    visitar(document.body);
    document.querySelectorAll('.admin__usuario').forEach(n => { n.textContent = 'Funcionario de Prueba'; });
    document.querySelectorAll('.admin__avatar').forEach(n => { n.textContent = 'FP'; });
  });
}

async function foto(nombre) {
  await esperar(600);
  await anonimizar();
  await page.screenshot({ path: path.join(SALIDA, `${nombre}.png`) });
  console.log(`  ${nombre}.png`);
}

async function ficha() {
  await page.goto(`${BASE}/Alumnos/Detalle/${ALUMNO}?anio=2027`, { waitUntil: 'domcontentloaded' });
  await esperar(1400);
}

console.log(`Capturando desde ${BASE}`);

// 1 · Bloque del egreso, con el botón de registro.
await entrar(SECRETARIA);
await ficha();
const botonEgreso = page.getByRole('button', { name: /registrar egreso/i });
const yaEgresado = /Egresado de 8º básico/i.test(await page.locator('body').innerText());

if (await botonEgreso.count()) {
  await botonEgreso.scrollIntoViewIfNeeded();
  await foto('22-egreso-bloque');

  // 2 · Egreso registrado y constancia.
  await botonEgreso.click();
  await page.waitForLoadState('domcontentloaded');
  await esperar(1600);
} else if (!yaEgresado) {
  throw new Error('no apareció el botón Registrar egreso');
}
const textoFicha = await page.locator('body').innerText();
if (!/Egresado de 8º básico/i.test(textoFicha)) throw new Error('el egreso no quedó registrado');
await page.getByText(/Egresado de 8º básico/i).first().scrollIntoViewIfNeeded();
await foto('23-egreso-registrado');

const yaTieneConstancia = /CEG-\d{4}-\d{6}/.test(await page.locator('body').innerText());
const botonConstancia = page.getByRole('button', { name: /constancia de egreso/i });
if (!yaTieneConstancia && (await botonConstancia.count())) {
  const [pdf] = await Promise.all([
    page.waitForEvent('popup', { timeout: 15000 }),
    botonConstancia.click(),
  ]);
  const respuesta = await pdf.waitForLoadState('domcontentloaded').catch(() => null);
  await pdf.close().catch(() => {});
  console.log(`  constancia emitida (${respuesta === null ? 'descargada' : 'abierta'})`);
}

await ficha();
const folio = (await page.locator('body').innerText()).match(/CEG-\d{4}-\d{6}/);
if (!folio) throw new Error('la ficha no lista el folio de la constancia');
console.log(`  folio: ${folio[0]}`);
await page.getByText(folio[0]).first().scrollIntoViewIfNeeded();
await foto('24-constancia-egreso');

// 3 · Reporte de egresados del año.
await page.goto(`${BASE}/Reportes/Egresados?anio=2027`, { waitUntil: 'domcontentloaded' });
await esperar(1200);
if (!/Estudiante de Prueba|Javiera/i.test(await page.locator('body').innerText())) {
  throw new Error('el reporte de egresados no trae la fila');
}
await foto('25-reporte-egresados');

// 4 · Corrección de la ficha: casilla de nueva firma en el paso 8.
await page.goto(`${BASE}/Alumnos/Detalle/${ALUMNO_CORRECCION}?anio=2027`, { waitUntil: 'domcontentloaded' });
await esperar(1400);
const corregir = page.getByRole('button', { name: /corregir ficha/i }).first();
if (!(await corregir.count())) throw new Error('no apareció el botón de corrección');
await corregir.click();
await page.waitForLoadState('domcontentloaded');
await esperar(1200);
await page.goto(`${BASE}/Ficha/Paso/8`, { waitUntil: 'domcontentloaded' });
await esperar(1200);
const casilla = page.getByText(/Este cambio exige nueva firma del apoderado/i).first();
if (!(await casilla.count())) throw new Error('no aparece la casilla de nueva firma en el paso 8');
await casilla.scrollIntoViewIfNeeded();
await foto('26-corregir-firma');

// 5 · Inspectoría: ficha sin salud ni judicial y sin CSV de egresados.
await salir();
await entrar(INSPECTORIA);
await ficha();
await page.locator('#pestana-salud').first().click();
await esperar(900);
const panelSalud = await page.locator('#panel-salud').innerText();
if (!/no incluye la consulta de datos de salud/i.test(panelSalud)) {
  throw new Error('la pestaña Salud de Inspectoría no muestra el aviso de permiso');
}
if (/situación médica declarada|sale solo al baño|necesidades de atención/i.test(panelSalud)) {
  throw new Error('Inspectoría todavía ve datos de salud');
}
console.log('  Inspectoría: pestaña Salud sin datos, con aviso de permiso');
await foto('27-inspectoria-sin-salud');

const csv = await page.request.get(`${BASE}/Reportes/EgresadosCsv?anio=2027`, { maxRedirects: 0 });
console.log(`  CSV de egresados para Inspectoría: HTTP ${csv.status()}`);
if (csv.status() === 200 && /text\/csv/i.test(csv.headers()['content-type'] ?? '')) {
  throw new Error('Inspectoría pudo descargar el CSV de egresados');
}

await navegador.close();
console.log('Listo.');
