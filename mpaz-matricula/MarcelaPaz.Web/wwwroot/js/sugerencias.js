/* Sugerencias de escritura: los campos marcados con data-sugerencias muestran
   opciones sólo mientras se escribe. Nada aparece al enfocar ni al hacer clic.
   La lista sale de un <div hidden data-lista> con el mismo nombre que indica
   el campo, así que no hay llamadas al servidor. */
(() => {
    'use strict';

    const MAXIMO = 8;

    let caja = null;
    let campoAbierto = null;
    let opciones = [];
    let marcada = -1;

    const normalizar = texto => (texto || '')
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .toLowerCase();

    // Las opciones vienen de un <div hidden data-lista> separado por «|».
    const datosDe = campo => {
        if (campo.datosSugerencias) {
            return campo.datosSugerencias;
        }

        const nombre = campo.getAttribute('data-sugerencias') || '';
        const nodo = document.querySelector('[data-lista="' + nombre + '"]');

        campo.datosSugerencias = nodo
            ? nodo.textContent.split('|').map(opcion => opcion.trim()).filter(Boolean)
            : [];

        return campo.datosSugerencias;
    };

    const cerrar = () => {
        if (caja && caja.parentNode) {
            caja.parentNode.removeChild(caja);
        }

        caja = null;
        opciones = [];
        marcada = -1;

        if (campoAbierto) {
            campoAbierto.setAttribute('aria-expanded', 'false');
            campoAbierto.removeAttribute('aria-activedescendant');
            campoAbierto = null;
        }
    };

    // La lista cuelga del documento, no del bloque plegado: así el recorte de
    // los <details> no la tapa.
    const abrir = campo => {
        if (!caja) {
            caja = document.createElement('ul');
            caja.className = 'sugerencias';
            caja.id = 'sugerencias-' + (campo.name || 'campo');
            caja.setAttribute('role', 'listbox');
            document.body.appendChild(caja);
        }

        campo.setAttribute('role', 'combobox');
        campo.setAttribute('aria-autocomplete', 'list');
        campo.setAttribute('aria-controls', caja.id);
        campo.setAttribute('aria-expanded', 'true');
        campoAbierto = campo;

        const delCampo = campo.getBoundingClientRect();

        caja.style.top = (delCampo.bottom + 4) + 'px';
        caja.style.left = delCampo.left + 'px';
        caja.style.width = delCampo.width + 'px';
    };

    const marcar = indice => {
        if (!caja || !opciones.length) {
            return;
        }

        marcada = (indice + opciones.length) % opciones.length;

        Array.from(caja.children).forEach((item, posicion) => {
            const activa = posicion === marcada;
            item.setAttribute('aria-selected', activa ? 'true' : 'false');

            if (activa) {
                item.scrollIntoView({ block: 'nearest' });
            }
        });

        campoAbierto.setAttribute('aria-activedescendant', caja.id + '-' + marcada);
    };

    const elegir = (campo, valor) => {
        campo.value = valor;
        campo.dispatchEvent(new Event('input', { bubbles: true }));
        campo.dispatchEvent(new Event('change', { bubbles: true }));
        cerrar();
    };

    const pintar = campo => {
        const texto = (campo.value || '').trim();

        if (!texto || !document.body.contains(campo)) {
            cerrar();
            return;
        }

        const buscado = normalizar(texto);
        const empiezan = [];
        const contienen = [];

        datosDe(campo).forEach(opcion => {
            const valor = normalizar(opcion);

            if (valor.startsWith(buscado)) {
                empiezan.push(opcion);
            } else if (valor.includes(buscado)) {
                contienen.push(opcion);
            }
        });

        const resultado = empiezan.concat(contienen).slice(0, MAXIMO);

        if (!resultado.length) {
            cerrar();
            return;
        }

        abrir(campo);
        caja.textContent = '';
        opciones = resultado;
        marcada = -1;

        resultado.forEach((opcion, indice) => {
            const item = document.createElement('li');
            item.className = 'sugerencias__opcion';
            item.id = caja.id + '-' + indice;
            item.setAttribute('role', 'option');
            item.setAttribute('aria-selected', 'false');
            item.textContent = opcion;
            caja.appendChild(item);
        });
    };

    const campoDe = elemento =>
        elemento && elemento.closest ? elemento.closest('[data-sugerencias]') : null;

    document.addEventListener('input', evento => {
        const campo = campoDe(evento.target);

        if (campo) {
            pintar(campo);
        }
    });

    document.addEventListener('keydown', evento => {
        const campo = campoDe(evento.target);

        if (!campo || campo !== campoAbierto || !opciones.length) {
            return;
        }

        if (evento.key === 'ArrowDown' || evento.key === 'ArrowUp') {
            evento.preventDefault();
            marcar(marcada + (evento.key === 'ArrowDown' ? 1 : -1));
            return;
        }

        if (evento.key === 'Enter' && marcada >= 0) {
            evento.preventDefault();
            elegir(campo, opciones[marcada]);
            return;
        }

        if (evento.key === 'Escape') {
            evento.preventDefault();
            cerrar();
        }
    });

    // El clic no debe quitar el foco del campo antes de elegir la opción.
    document.addEventListener('mousedown', evento => {
        if (evento.target.closest && evento.target.closest('.sugerencias__opcion')) {
            evento.preventDefault();
        }
    });

    document.addEventListener('click', evento => {
        const item = evento.target.closest && evento.target.closest('.sugerencias__opcion');

        if (item && campoAbierto && caja && caja.contains(item)) {
            elegir(campoAbierto, item.textContent);
        }
    });

    window.addEventListener('scroll', () => {
        if (caja) {
            cerrar();
        }
    }, true);

    window.addEventListener('resize', () => {
        if (caja) {
            cerrar();
        }
    });

    document.addEventListener('focusout', evento => {
        const campo = campoDe(evento.target);

        if (campo && campo === campoAbierto) {
            window.setTimeout(() => {
                if (document.activeElement !== campo) {
                    cerrar();
                }
            }, 100);
        }
    });
})();
