// Siembra de MOCKs por el sistema (nunca SQL directo).
// Crea 8 matrículas ficticias vía el wizard, una por perfil, para probar cada
// funcionalidad: ficha completa, salud, PIE, sin padre, salida solo,
// restricción judicial, autorizaciones en No e IPE extranjero.
//
// Todo queda identificable: apellido paterno MOCK + etiqueta en el materno
// (p. ej. "MOCK COMPLETO"), correo @mock.mpaz.cl y RUN/IPE únicos por corrida.
// El reinicio posterior usa database/modulos/matricula/datos-prueba/
// limpiar-para-carga-manual.sql (ese sí es TRUNCATE directo, solo para vaciar).
//
// Uso:
//   cd mpaz-matricula/pruebas-visuales
//   npm install (una vez) + npx playwright install chromium (una vez)
//   BASE_URL=http://localhost:5199 node sembrar-mocks.mjs
//   BASE_URL=http://localhost:5199 SOLO=SALUD node sembrar-mocks.mjs
//
// Requiere el portal corriendo y la clave de SECRETARIA en
// CLAVE_SECRETARIA (o CLAVE / CLAVE_NUEVA como respaldo).
// No deja evidencias en video: solo LOG por consola con los RUN creados.

import { chromium } from 'playwright';
import {
  BASE,
  SECRETARIA,
  asegurarSesion,
  estado,
  guardarYSiguiente,
  irA,
  llenar,
  pag,
  pausa,
  radio,
  runUnico,
  seleccionar,
  abrirDetalles,
} from './flujos/comun.mjs';

const SOLO = (process.env.SOLO ?? '').split(',').map((s) => s.trim().toUpperCase()).filter(Boolean);

// Ocho perfiles: uno por funcionalidad. El materno lleva la etiqueta MOCK.
const PERFILES = [
  {
    tag: 'COMPLETO', nombres: 'Alex MOCK', materno: 'MOCK COMPLETO',
    nivel: '2º básico', letra: 'A', tipoDoc: 'RUN', nacimiento: '2018-03-15',
    salud: 'No', pie: 'No', paracetamol: 'Si', bano: 'No',
    img: 'Si', conv: 'Si', pieAuth: 'No', salidaSolo: 'No', restriccion: 'No',
  },
  {
    tag: 'SALUD', nombres: 'Sam MOCK', materno: 'MOCK SALUD',
    nivel: '3º básico', letra: 'B', tipoDoc: 'RUN', nacimiento: '2017-06-20',
    salud: 'Si', medica1: ['Asma bronquial', 'Crisis con esfuerzo físico', 'Si'],
    pie: 'No', paracetamol: 'No', bano: 'No',
    img: 'Si', conv: 'Si', pieAuth: 'No', salidaSolo: 'No', restriccion: 'No',
  },
  {
    tag: 'PIE', nombres: 'Paz MOCK', materno: 'MOCK PIE',
    nivel: '4º básico', letra: 'A', tipoDoc: 'RUN', nacimiento: '2016-09-02',
    salud: 'No', pie: 'Si', pieDx: 'Si', pieApoyos: 'Apoyo pedagógico aula de recursos MOCK',
    paracetamol: 'Si', bano: 'No',
    img: 'Si', conv: 'Si', pieAuth: 'Si', salidaSolo: 'No', restriccion: 'No',
  },
  {
    tag: 'SINPADRE', nombres: 'Luz MOCK', materno: 'MOCK SINPADRE',
    nivel: '1º básico', letra: 'B', tipoDoc: 'RUN', nacimiento: '2019-01-10',
    sinPadre: true, salud: 'No', pie: 'No', paracetamol: 'No', bano: 'No',
    img: 'Si', conv: 'No', pieAuth: 'No', salidaSolo: 'No', restriccion: 'No',
  },
  {
    tag: 'SALIDASOLO', nombres: 'Rio MOCK', materno: 'MOCK SALIDASOLO',
    nivel: '5º básico', letra: 'A', tipoDoc: 'RUN', nacimiento: '2015-05-05',
    salud: 'No', pie: 'No', paracetamol: 'Si', bano: 'No',
    img: 'Si', conv: 'Si', pieAuth: 'No', salidaSolo: 'Si', restriccion: 'No',
  },
  {
    tag: 'RESTRICCION', nombres: 'Sol MOCK', materno: 'MOCK RESTRICCION',
    nivel: '6º básico', letra: 'B', tipoDoc: 'RUN', nacimiento: '2014-02-09',
    salud: 'No', pie: 'No', paracetamol: 'Si', bano: 'No',
    img: 'Si', conv: 'Si', pieAuth: 'No', salidaSolo: 'No', restriccion: 'Si',
  },
  {
    tag: 'AUTNO', nombres: 'Neo MOCK', materno: 'MOCK AUTNO',
    nivel: '7º básico', letra: 'A', tipoDoc: 'RUN', nacimiento: '2013-08-21',
    salud: 'No', pie: 'No', paracetamol: 'No', bano: 'No',
    img: 'No', conv: 'No', pieAuth: 'No', salidaSolo: 'No', restriccion: 'No',
  },
  {
    tag: 'IPE', nombres: 'Ipe MOCK', materno: 'MOCK IPE',
    nivel: 'Kínder', letra: '', tipoDoc: 'IPE', nacimiento: '2020-10-05',
    salud: 'No', pie: 'Pendiente', paracetamol: 'No', bano: 'No',
    img: 'Si', conv: 'Si', pieAuth: 'No', salidaSolo: 'No', restriccion: 'No',
  },
];

async function sembrarPerfil(p, i) {
  const page = pag();
  const run = p.tipoDoc === 'IPE' ? `IPE${Date.now().toString().slice(-8)}${i}` : runUnico(i * 7);
  const runMadre = runUnico(100 + i * 7);
  const runPadre = runUnico(200 + i * 7);
  const runRetiro = runUnico(300 + i * 7);

  // Entrada: matrícula nueva desde el panel.
  await irA('/', 1200);
  await page.getByRole('button', { name: /matrícula nueva/i }).first().click();
  await page.waitForLoadState('domcontentloaded');
  await page.getByRole('heading', { name: /paso 1/i }).waitFor({ timeout: 10000 });
  await abrirDetalles();

  // Paso 1 · estudiante.
  await seleccionar('#Curso_Nivel', { label: p.nivel });
  if (p.letra) await seleccionar('#Curso_Letra', { label: p.letra });
  await seleccionar('#Tipo_Identificador', p.tipoDoc === 'IPE' ? 'IPE' : 'RUN');
  await llenar('#Nombres', p.nombres);
  await llenar('#Apellido_Paterno', 'MOCK');
  await llenar('#Apellido_Materno', p.materno);
  await llenar('#Cedula_Identidad', run);
  await llenar('#Fecha_Nacimiento', p.nacimiento);
  await llenar('#Nacionalidad', p.tipoDoc === 'IPE' ? 'Venezolana' : 'Chilena');
  await llenar('#Domicilio', 'Calle MOCK 123, Villa Prueba');
  await llenar('#Comuna', 'San Bernardo');
  await guardarYSiguiente(2);

  // Paso 2 · madre (+ padre salvo SINPADRE).
  await abrirDetalles();
  await llenar('#Madre_Nombre_Apellido', 'María MOCK Madre');
  await llenar('#Madre_Cedula_Identidad', runMadre);
  await llenar('#Madre_Telefono', '+56912345678');
  await seleccionar('#Madre_Escolaridad', { label: 'Educación media' });
  await llenar('#Madre_Domicilio', 'Calle MOCK 123, San Bernardo');
  await llenar('#Madre_Correo', `madre.mock.${p.tag.toLowerCase()}@mock.mpaz.cl`);
  await radio('Restriccion_Madre', p.restriccion);
  if (p.restriccion === 'Si') {
    await radio('Restriccion_Madre_Tipo', 'Judicial');
    await llenar('#Restriccion_Madre_Detalle', 'Restricción judicial MOCK de prueba');
  }
  if (!p.sinPadre) {
    await llenar('#Padre_Nombre_Apellido', 'Luis MOCK Padre');
    await llenar('#Padre_Cedula_Identidad', runPadre);
    await llenar('#Padre_Telefono', '+56922345678');
    await seleccionar('#Padre_Escolaridad', { label: 'Educación media' });
    await llenar('#Padre_Domicilio', 'Calle MOCK 123, San Bernardo');
    await llenar('#Padre_Correo', `padre.mock.${p.tag.toLowerCase()}@mock.mpaz.cl`);
    await radio('Restriccion_Padre', 'No');
  }
  await guardarYSiguiente(3);

  // Paso 3 · apoderado principal (= madre).
  await abrirDetalles();
  await llenar('#Principal_Nombre_Apellido', 'María MOCK Madre');
  await llenar('#Principal_Cedula_Identidad', runMadre);
  await llenar('#Principal_Telefono', '+56912345678');
  await llenar('#Principal_Vinculo', 'Madre');
  await llenar('#Principal_Correo', `madre.mock.${p.tag.toLowerCase()}@mock.mpaz.cl`);
  await guardarYSiguiente(4);

  // Paso 4 · contacto de emergencia.
  await abrirDetalles();
  await llenar('#Contacto1_Identificacion', 'Juana MOCK Contacto');
  await llenar('#Contacto1_Telefono', '+56911223344');
  await llenar('#Contacto1_Vinculo', 'Abuela');
  await guardarYSiguiente(5);

  // Paso 5 · retiro.
  await abrirDetalles();
  await radio('SalidaSolo', p.salidaSolo);
  if (p.salidaSolo === 'No') {
    await llenar('#Retiro1_Nombre', 'Rosa MOCK Retiro');
    await llenar('#Retiro1_Vinculo', 'Tía');
  }
  await guardarYSiguiente(6);

  // Paso 6 · salud y PIE (sin contacto sanitario: no existe en el wizard actual).
  await abrirDetalles();
  await radio('ParticipaPie', p.pie);
  if (p.pie !== 'No') {
    if (p.pieDx) await radio('PieDiagnostico', p.pieDx);
    if (p.pieApoyos) await llenar('#PieApoyos', p.pieApoyos);
  }
  await radio('AutorizaParacetamol', p.paracetamol);
  await radio('TieneSituacionMedica', p.salud);
  if (p.salud === 'Si' && p.medica1) {
    await llenar('#Medica1_Identificacion', p.medica1[0]);
    await llenar('#Medica1_Situacion', p.medica1[1]);
    await radio('Medica1_Tratamiento', p.medica1[2]);
  }
  await radio('SalidaBano', p.bano);
  await guardarYSiguiente(7);

  // Paso 7 · autorizaciones.
  await abrirDetalles();
  await radio('AutorizaImagen', p.img);
  await radio('AutorizaConvivencia', p.conv);
  await radio('AutorizaPie', p.pieAuth);
  await guardarYSiguiente(8);

  // Paso 8 · revisión y confirmación legal.
  await page.locator('.wizard__revision').waitFor({ timeout: 10000 });
  await page.locator('#Confirmo_Revision').check({ force: true });
  await guardarYSiguiente('guardada');
  await page.getByRole('heading', { name: /ficha guardada/i }).waitFor({ timeout: 15000 });
  await page.goto(`${BASE}/Alumnos?q=${encodeURIComponent(run)}`);
  const fila = page.locator('tbody tr').filter({ hasText: p.nombres });
  await fila.waitFor({ timeout: 10000 });
  await fila.locator('.alumnos__ver').click();
  await page.waitForLoadState('domcontentloaded');
  if (!(await page.locator('body').innerText()).includes(p.nombres)) {
    throw new Error('No aparece el estudiante guardado en su detalle');
  }
  const enlacePdf = await page.getByRole('link', { name: 'Descargar formulario', exact: true }).getAttribute('href');
  const respuestaPdf = await contexto.request.get(new URL(enlacePdf, BASE).href);
  const pdf = await respuestaPdf.body();
  if (!respuestaPdf.ok() || !respuestaPdf.headers()['content-type']?.includes('application/pdf')
      || pdf.subarray(0, 5).toString() !== '%PDF-' || pdf.length < 1000) {
    throw new Error(`PDF inválido: HTTP ${respuestaPdf.status()}`);
  }
  console.log(`[OK] Registro persistido ${page.url()}; PDF válido ${pdf.length} bytes`);
  return run;
}

const navegador = await chromium.launch({ headless: process.env.HEADLESS === '1' });
const contexto = await navegador.newContext({ viewport: { width: 1366, height: 820 }, ignoreHTTPSErrors: true });
estado.navegador = navegador;
estado.contexto = contexto;
estado.page = await contexto.newPage();

console.log(`Siembra de MOCKs contra ${BASE} como ${SECRETARIA}`);
const creados = [];
try {
  await asegurarSesion(SECRETARIA);
  for (let i = 0; i < PERFILES.length; i += 1) {
    const p = PERFILES[i];
    if (SOLO.length > 0 && !SOLO.includes(p.tag)) continue;
    try {
      const run = await sembrarPerfil(p, i);
      creados.push(`${p.tag}: ${run}`);
      console.log(`[OK] MOCK-${p.tag} — RUN ${run}`);
    } catch (e) {
      const errores = await pag().locator('.validation-summary-errors, .field-validation-error, [data-ux-resumen-errores], .acceso__error').allTextContents();
      console.log(`[FALLO] MOCK-${p.tag} — ${String(e.message ?? e).slice(0, 220)}`);
      console.log(`Validación: ${errores.join(' | ') || 'Sin mensaje de validación visible'}`);
      throw e;
    }
    await pausa(600);
  }
} finally {
  await navegador.close();
}

console.log(`\nResumen: ${creados.length} MOCKs creados por el sistema (no por SQL):`);
creados.forEach((c) => console.log(`  - ${c}`));
console.log('Reinicio posterior: psql -X -v ON_ERROR_STOP=1 -f database/modulos/matricula/datos-prueba/limpiar-para-carga-manual.sql');
if (creados.length === 0) process.exit(1);
