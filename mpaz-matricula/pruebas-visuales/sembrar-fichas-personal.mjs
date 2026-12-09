// Siembra de fichas MOCK de salud del personal por el sistema (no SQL).
// Crea hasta 3 fichas ficticias vía /personal/fichas-medicas/nuevo con sesión
// UTP: Fonasa con alergia, Isapre sin antecedentes, y transfusión No con motivo.
// Usa los funcionarios sin ficha que ofrece el propio formulario; el RUN es
// generado válido y los contactos llevan marca MOCK para el reinicio posterior.
//
// Uso:
//   BASE_URL=http://localhost:5199 CLAVE_UTP=xxx node sembrar-fichas-personal.mjs
//   MAX_FICHAS=2 BASE_URL=http://localhost:5199 CLAVE_UTP=xxx node sembrar-fichas-personal.mjs
//
// Requiere el portal corriendo. Reinicio: limpiar-para-carga-manual.sql.

import { chromium } from 'playwright';
import { randomBytes } from 'node:crypto';
import {
  BASE,
  UTP,
  ADMIN,
  asegurarSesion,
  estado,
  irA,
  llenar,
  pag,
  pausa,
  radio,
  runUnico,
  seleccionar,
} from './flujos/comun.mjs';

const MAX = Number(process.env.MAX_FICHAS ?? 3);

// Tres perfiles rotativos para cubrir: previsión, antecedentes y transfusión No.
const PERFILES = [
  {
    tag: 'FONASA-ALERGIA', sistema: 'Fonasa', centro: 'Consultorio MOCK Norte',
    alergias: 'Alergia MOCK a penicilina', cronicas: '', medicamentos: '',
    transfusion: 'Si', motivo: '',
  },
  {
    tag: 'ISAPRE-SANA', sistema: 'Isapre', centro: 'Clínica MOCK Sur',
    alergias: '', cronicas: '', medicamentos: '',
    transfusion: 'Si', motivo: '',
  },
  {
    tag: 'TRANSFUSION-NO', sistema: 'Otro', centro: 'Hospital MOCK Central',
    alergias: '', cronicas: 'Hipertensión MOCK controlada', medicamentos: 'Losartán MOCK',
    transfusion: 'No', motivo: 'Motivo MOCK de prueba (rechazo a transfusión)',
  },
];

const navegador = await chromium.launch({ headless: process.env.HEADLESS === '1' });
const contexto = await navegador.newContext({ viewport: { width: 1366, height: 820 }, ignoreHTTPSErrors: true });
estado.navegador = navegador;
estado.contexto = contexto;
estado.page = await contexto.newPage();

console.log(`Siembra de fichas MOCK del personal contra ${BASE} como ${UTP}`);
const creadas = [];
try {
  for (let i = 0; i < Math.min(MAX, PERFILES.length); i += 1) {
    const p = PERFILES[i];
    try {
      await asegurarSesion(ADMIN);
      await irA('/admin/funcionarios/crear');
      const nombreMock = `MOCK PERSONAL ${p.tag}`;
      await llenar('#Nombre', nombreMock);
      await llenar('#Correo', `mock.personal.${p.tag.toLowerCase()}@example.invalid`);
      await llenar('#Contrasena', `Mock!9aA${randomBytes(18).toString('hex')}`);
      await pag().locator('[name="Roles"][value="DOCENTE"]').check();
      await pag().getByRole('button', { name: 'Crear funcionario', exact: true }).click();
      await pag().waitForURL('**/admin/funcionarios');
      await pag().locator('tbody tr').filter({ hasText: nombreMock }).waitFor();
      console.log(`[OK] Funcionario ${nombreMock} creado por el sistema`);
      await asegurarSesion(UTP);
      await irA('/personal/fichas-medicas/nuevo', 1200);
      const page = pag();

      // Solo quedan funcionarios sin ficha en el combo; si no hay, se termina.
      const opciones = await page.locator('#FuncionarioId option').all();
      let elegida = null;
      for (const o of opciones) {
        const v = await o.getAttribute('value');
        const nombre = await o.innerText();
        if (v && nombre.trim() === nombreMock) { elegida = v; break; }
      }
      if (!elegida) {
        console.log('Sin funcionarios MOCK o de prueba disponibles: no se crearán fichas para personal real.');
        break;
      }
      const nombreCombo = await page.locator(`#FuncionarioId option[value="${elegida}"]`).innerText().catch(() => elegida);

      await seleccionar('#FuncionarioId', elegida);
      await pausa(600); // data-ux-nombre-desde autocompleta el nombre
      await llenar('#NombreCompleto', nombreMock);
      await llenar('#Rut', runUnico(500 + i * 11));
      await llenar('#TelefonoPersonal', '+56999000001');
      await llenar('#DireccionPersonal', 'Calle MOCK Personal 123, San Bernardo');
      await llenar('#Contacto1Nombre', 'Contacto MOCK Uno');
      await llenar('#Contacto1Telefono', `+5699911000${i}`);
      await seleccionar('#SistemaSalud', { label: p.sistema });
      await llenar('#CentroMedicoPreferente', p.centro);
      await llenar('#CentroUbicacion', 'Av. MOCK 456, San Bernardo');
      await llenar('#AlergiasMedicamentos', p.alergias);
      await llenar('#EnfermedadesCronicas', p.cronicas);
      await llenar('#MedicamentosFrecuentes', p.medicamentos);
      await radio('AceptaTransfusion', p.transfusion);
      if (p.motivo) await llenar('#MotivoTransfusion', p.motivo);

      await page.getByRole('button', { name: /guardar ficha/i }).click();
      await page.waitForLoadState('domcontentloaded');
      await pausa(1200);
      const url = page.url();
      if (!url.endsWith('/personal/fichas-medicas')) {
        const errores = await page.locator('.acceso__error').allInnerTexts().catch(() => []);
        throw new Error(`el formulario no avanzó: ${errores.join(' | ').slice(0, 220)}`);
      }
      const fila = page.locator('tbody tr').filter({ hasText: nombreMock });
      await fila.waitFor({ timeout: 10000 });
      const ver = await fila.getByRole('link', { name: 'Ver ficha', exact: true }).getAttribute('href');
      const pdf = await fila.getByRole('link', { name: 'PDF', exact: true }).getAttribute('href');
      await page.goto(new URL(ver, BASE).href);
      const detalle = await page.locator('body').innerText();
      for (const texto of [nombreMock, p.centro, 'Contacto MOCK Uno', p.motivo || p.sistema]) {
        if (!detalle.includes(texto)) throw new Error(`Falta dato persistido: ${texto}`);
      }
      const respuesta = await contexto.request.get(new URL(pdf, BASE).href);
      const bytes = await respuesta.body();
      if (!respuesta.ok() || !respuesta.headers()['content-type']?.includes('application/pdf')
          || bytes.subarray(0, 5).toString() !== '%PDF-' || bytes.length < 1000) {
        throw new Error(`PDF inválido: HTTP ${respuesta.status()}`);
      }
      console.log(`[OK] Detalle persistido ${ver}; PDF válido ${bytes.length} bytes`);
      creadas.push(`${p.tag}: ${nombreCombo.trim()}`);
      console.log(`[OK] MOCK ficha personal ${p.tag} — ${nombreCombo.trim()}`);
    } catch (e) {
      console.log(`[FALLO] MOCK ficha ${PERFILES[i].tag} — ${String(e.message ?? e).slice(0, 220)}`);
      throw e;
    }
    await pausa(600);
  }
} finally {
  await navegador.close();
}

console.log(`\nResumen: ${creadas.length} fichas MOCK del personal creadas por el sistema:`);
creadas.forEach((c) => console.log(`  - ${c}`));
console.log('Reinicio posterior: psql -X -v ON_ERROR_STOP=1 -f database/modulos/matricula/datos-prueba/limpiar-para-carga-manual.sql');
if (creadas.length === 0) process.exit(1);
