// Crea (en la copia local) la cuenta de Identity de cada cuenta de prueba y la
// enlaza con su funcionario. El portal crea la cuenta en el primer ingreso; el
// enlace sso_sujeto es lo que le da roles y permisos.
import { chromium } from 'playwright';
import { spawnSync } from 'node:child_process';

const BASE = process.env.BASE_URL ?? 'http://127.0.0.1:5199';
const CLAVE = process.env.CLAVE;
const CUENTAS = (process.env.CUENTAS ?? '').split(',').map(s => s.trim()).filter(Boolean);

if (!CLAVE) throw new Error('Falta CLAVE');
if (CUENTAS.length === 0) throw new Error('Falta CUENTAS (lista separada por comas)');

const navegador = await chromium.launch({ headless: true });
const page = await navegador.newPage();

for (const correo of CUENTAS) {
  await page.goto(`${BASE}/Cuenta/Login`, { waitUntil: 'domcontentloaded' });
  await page.getByLabel(/correo institucional/i).fill(correo);
  await page.getByLabel(/^contraseña$/i).first().fill(CLAVE);
  await page.getByRole('button', { name: /ingresar/i }).click();
  await page.waitForLoadState('domcontentloaded');
  await page.waitForTimeout(1200);
  // Se cierra la sesión para no arrastrar la cookie al siguiente ingreso.
  const salir = page.getByRole('button', { name: /cerrar sesión/i }).first();
  if (await salir.count()) {
    await salir.click();
    await page.waitForLoadState('domcontentloaded');
  }
  console.log(`${correo} → ${page.url().includes('CambiarContrasena') ? 'pide cambio' : 'ok'}`);
}

await navegador.close();
