/* Mejoras de fluidez y feedback de carga, sin dependencias ni cambios de flujo. */
(() => {
    'use strict';

    const reducido = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    document.documentElement.classList.add('ux-js');

    // Envío automático al cambiar un filtro. Antes iba en un atributo inline
    // (onchange), que la CSP de producción bloquea por no permitir inline.
    document.addEventListener('change', evento => {
        const campo = evento.target instanceof Element
            ? evento.target.closest('[data-ux-enviar-al-cambiar]')
            : null;

        if (!campo || !campo.form) {
            return;
        }

        if (typeof campo.form.requestSubmit === 'function') {
            campo.form.requestSubmit();
        } else {
            campo.form.submit();
        }
    });

    // Pre-kínder y Kínder son cursos neutros, sin letra. La letra sólo se
    // pide de 1º a 8º básico.
    const ajustarCurso = () => {
        const nivel = document.getElementById('Curso_Nivel');
        const letra = document.getElementById('Curso_Letra');
        const campo = letra ? letra.closest('[data-ux-curso-letra]') : null;

        if (!nivel || !letra || !campo) {
            return;
        }

        const sinLetra = nivel.value === 'Pre-kínder' || nivel.value === 'Kínder';

        campo.hidden = sinLetra;
        campo.style.display = sinLetra ? 'none' : '';
        letra.disabled = sinLetra;

        if (sinLetra) {
            letra.value = '';
        }
    };

    document.addEventListener('change', evento => {
        if (evento.target instanceof HTMLElement && evento.target.id === 'Curso_Nivel') {
            ajustarCurso();
        }
    });

    // El wizard reemplaza el paso sin recargar la página: se reajusta al cambiar.
    const pasoFicha = document.getElementById('ficha-paso');

    if (pasoFicha) {
        new MutationObserver(ajustarCurso).observe(pasoFicha, { childList: true });
    }

    ajustarCurso();

    // Grupos opcionales: repetir clic o Espacio quita la respuesta marcada.
    document.querySelectorAll('[data-ux-radio-desmarcable]').forEach(grupo => {
        const radios = Array.from(grupo.querySelectorAll('input[type="radio"]'));
        let seleccionado = radios.find(radio => radio.checked) || null;

        radios.forEach(radio => {
            radio.addEventListener('click', () => {
                if (seleccionado === radio) {
                    radio.checked = false;
                    seleccionado = null;
                    radio.dispatchEvent(new Event('input', { bubbles: true }));
                    radio.dispatchEvent(new Event('change', { bubbles: true }));
                } else {
                    seleccionado = radio;
                }
            });
            radio.addEventListener('change', () => {
                seleccionado = radios.find(opcion => opcion.checked) || null;
            });
        });
        grupo.closest('form').addEventListener('reset', () => {
            window.setTimeout(() => {
                seleccionado = radios.find(radio => radio.checked) || null;
            }, 0);
        });
    });

    // Barra de progreso superior durante navegaciones y envíos.
    const barra = document.createElement('div');
    barra.id = 'ux-progreso';
    barra.setAttribute('aria-hidden', 'true');
    document.body.appendChild(barra);

    // Velo con rueda de carga para envíos que tardan (envío a revisión).
    const velo = document.createElement('div');
    velo.className = 'ux-cargando';
    velo.setAttribute('role', 'status');
    velo.setAttribute('aria-live', 'polite');
    velo.innerHTML = '<span class="ux-cargando__rueda" aria-hidden="true"></span>'
        + '<p class="ux-cargando__texto"></p>';
    document.body.appendChild(velo);

    const mostrarVelo = texto => {
        velo.querySelector('.ux-cargando__texto').textContent = texto || 'Procesando…';
        velo.classList.add('ux-cargando--visible');
    };

    let avance = 0;
    let temporizador = null;

    const empezar = () => {
        if (reducido) {
            return;
        }

        window.clearInterval(temporizador);
        avance = 12;
        barra.style.width = avance + '%';
        barra.classList.add('ux-progreso--visible');

        temporizador = window.setInterval(() => {
            avance += (88 - avance) * 0.12;
            barra.style.width = avance.toFixed(1) + '%';
        }, 180);
    };

    const terminar = () => {
        window.clearInterval(temporizador);

        if (!barra.classList.contains('ux-progreso--visible')) {
            return;
        }

        barra.style.width = '100%';

        window.setTimeout(() => {
            barra.classList.remove('ux-progreso--visible');
            barra.style.width = '0';
        }, 220);
    };

    window.addEventListener('load', terminar);
    window.addEventListener('pageshow', terminar);

    // Navegación interna: mostrar progreso de inmediato.
    document.addEventListener('click', evento => {
        if (evento.defaultPrevented || evento.button !== 0 || evento.metaKey || evento.ctrlKey
            || evento.shiftKey || evento.altKey) {
            return;
        }

        const enlace = evento.target.closest('a[href]');

        if (!enlace || enlace.target === '_blank' || enlace.hasAttribute('download')
            || enlace.dataset.uxSinProgreso !== undefined) {
            return;
        }

        const destino = new URL(enlace.href, window.location.href);

        if (destino.origin !== window.location.origin) {
            return;
        }

        if (destino.pathname === window.location.pathname && destino.hash) {
            return;
        }

        empezar();
    }, true);

    // Formularios: botón con spinner y bloqueo del doble envío.
    document.addEventListener('submit', evento => {
        const formulario = evento.target;

        if (!(formulario instanceof HTMLFormElement)) {
            return;
        }

        if (formulario.dataset.enviando === 'si') {
            evento.preventDefault();
            return;
        }

        // Acciones irreversibles: confirmar antes de bloquear el formulario,
        // para que cancelar no deje el botón girando.
        const confirmacion = evento.submitter && evento.submitter.dataset.uxConfirmar;

        if (confirmacion && !window.confirm(confirmacion)) {
            evento.preventDefault();
            return;
        }

        formulario.dataset.enviando = 'si';
        formulario.setAttribute('aria-busy', 'true');

        const boton = evento.submitter
            || formulario.querySelector('button[type="submit"], input[type="submit"]');

        if (boton) {
            boton.classList.add('is-loading');
            boton.setAttribute('aria-disabled', 'true');
        }

        empezar();

        if (formulario.dataset.uxEnvio) {
            mostrarVelo(formulario.dataset.uxEnvio);
        }

        // Con target="_blank" (certificado) la página no recarga: sin esto
        // el velo y el bloqueo quedarían para siempre. Se liberan solos.
        if (formulario.target === '_blank') {
            window.setTimeout(() => {
                velo.classList.remove('ux-cargando--visible');
                terminar();
                delete formulario.dataset.enviando;
                formulario.removeAttribute('aria-busy');
                if (boton) {
                    boton.classList.remove('is-loading');
                    boton.removeAttribute('aria-disabled');
                }
            }, 4000);
        }
    }, true);

    // Descargas generadas al vuelo (PDF): spinner mientras el archivo se genera.
    document.addEventListener('click', evento => {
        const enlace = evento.target.closest('a[data-ux-cargando]');

        if (!enlace) {
            return;
        }

        enlace.classList.add('is-loading');
        window.setTimeout(() => enlace.classList.remove('is-loading'), 6000);
    });

    // Vista previa del PDF: quitar el aviso de carga cuando el iframe está listo.
    document.querySelectorAll('.wizard__pdf-marco').forEach(marco => {
        const caja = marco.closest('.wizard__pdf');

        if (!caja) {
            return;
        }

        const listo = () => caja.classList.add('wizard__pdf--lista');

        if (marco.contentDocument && marco.contentDocument.readyState === 'complete') {
            listo();
        }

        marco.addEventListener('load', listo);
    });

    // Notificación flotante tras completar una acción: entra sola y se retira.
    document.querySelectorAll('[data-ux-toast]').forEach(aviso => {
        // La barra de acciones de la ficha es fija y puede ocupar dos filas:
        // la notificación se apoya sobre su alto real en lugar de un valor fijo.
        const barraFija = document.querySelector('.wizard__botones');

        const posicionar = () => {
            if (!barraFija || window.getComputedStyle(barraFija).position !== 'fixed') {
                return;
            }

            const altoBarra = window.innerHeight - barraFija.getBoundingClientRect().top;
            aviso.style.bottom = Math.max(16, Math.round(altoBarra + 28)) + 'px';
        };

        posicionar();
        window.addEventListener('resize', posicionar);

        // La barra cambia de alto si los botones pasan a dos filas o si las
        // fuentes terminan de cargar: se vuelve a medir en cada cambio.
        if (barraFija && 'ResizeObserver' in window) {
            new ResizeObserver(posicionar).observe(barraFija);
        }

        if (document.fonts && document.fonts.ready) {
            document.fonts.ready.then(posicionar);
            window.setTimeout(posicionar, 600);
        }

        window.setTimeout(() => aviso.classList.add('ux-toast--visible'), 20);

        let ida = null;

        const cerrar = () => {
            if (ida) {
                return;
            }

            ida = window.setTimeout(() => {
                aviso.classList.remove('ux-toast--visible');
                window.setTimeout(() => aviso.remove(), 300);
            }, 0);
        };

        const boton = aviso.querySelector('[data-ux-cerrar]');

        if (boton) {
            boton.addEventListener('click', cerrar);
        }

        // Cierre diferido, en pausa mientras se lee o se recorre con teclado
        // (WCAG 2.2.1 · contenido con límite de tiempo).
        let temporizadorCierre = null;

        const programar = () => {
            window.clearTimeout(temporizadorCierre);
            temporizadorCierre = window.setTimeout(cerrar, 12000);
        };

        const pausar = () => window.clearTimeout(temporizadorCierre);

        programar();
        aviso.addEventListener('mouseenter', pausar);
        aviso.addEventListener('mouseleave', programar);
        aviso.addEventListener('focusin', pausar);
        aviso.addEventListener('focusout', programar);
    });

    // Errores de validación: vínculo con el campo y foco en el resumen.
    const resumen = document.querySelector('[data-ux-resumen-errores]');

    if (resumen) {
        document.querySelectorAll('.field-validation-error[data-valmsg-for]').forEach((mensaje, indice) => {
            const nombre = mensaje.getAttribute('data-valmsg-for');
            const campo = document.querySelector('[name="' + nombre + '"]');

            if (!campo) {
                return;
            }

            if (!mensaje.id) {
                mensaje.id = 'error-campo-' + indice;
            }

            campo.setAttribute('aria-invalid', 'true');

            const descritos = (campo.getAttribute('aria-describedby') || '')
                .split(/\s+/)
                .filter(Boolean);

            if (!descritos.includes(mensaje.id)) {
                descritos.push(mensaje.id);
                campo.setAttribute('aria-describedby', descritos.join(' '));
            }
        });

        // El resumen también cubre campos sin mensaje inline y todas las
        // opciones de un grupo de radios, no sólo la primera.
        resumen.querySelectorAll('[data-ux-error-campo]').forEach((mensaje, indice) => {
            const nombre = mensaje.getAttribute('data-ux-error-campo');
            if (!nombre) {
                return; // Las reglas de bloque no pertenecen a un único campo.
            }
            mensaje.id = 'error-resumen-' + indice;
            document.querySelectorAll('[name]').forEach(campo => {
                if (campo.name !== nombre || campo.type === 'hidden') {
                    return;
                }
                campo.setAttribute('aria-invalid', 'true');
                const ids = new Set((campo.getAttribute('aria-describedby') || '').split(/\s+/).filter(Boolean));
                ids.add(mensaje.id);
                campo.setAttribute('aria-describedby', [...ids].join(' '));
                const seccion = campo.closest('details');
                if (seccion) {
                    seccion.open = true;
                }
            });
        });

        // Foco directo: requestAnimationFrame no corre en pestañas de fondo y
        // dejaría el error sin anunciar para quien llega desde otro programa.
        resumen.focus();
    } else {
        // Foco declarativo al cargar: título del folio, encabezados de paso.
        const destinoFoco = document.querySelector('[data-ux-foco]');

        if (destinoFoco) {
            destinoFoco.focus();
        }
    }

    // Copiar el folio y anunciar el resultado.
    document.querySelectorAll('[data-ux-copiar]').forEach(boton => {
        boton.addEventListener('click', () => {
            const valor = boton.getAttribute('data-ux-copiar') || '';
            const avisoCopia = document.querySelector('[data-ux-copiar-aviso]');

            const anunciar = texto => {
                if (avisoCopia) {
                    avisoCopia.textContent = texto;
                }
            };

            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(valor)
                    .then(() => anunciar(boton.getAttribute('data-ux-copiar-ok') || 'Copiado.'))
                    .catch(() => anunciar('No se pudo copiar. Anote el folio manualmente.'));
            } else {
                anunciar('No se pudo copiar. Anote el folio manualmente.');
            }
        });
    });

    // Confirmación guardada: la rueda se convierte en check, sin redirigir.
    document.querySelectorAll('.envio').forEach(envio => {
        if (reducido) {
            envio.classList.add('envio--listo');
            return;
        }

        window.setTimeout(() => envio.classList.add('envio--listo'), 900);
    });

    // Pestañas de la ficha del alumno: muestran un grupo de paneles sin
    // recargar. Sin JS, todos los paneles quedan visibles.
    document.querySelectorAll('[data-ux-pestanas]').forEach(navegacion => {
        const botones = Array.from(navegacion.querySelectorAll('[data-ux-pestana]'));

        if (botones.length === 0) {
            return;
        }

        const paneles = Array.from(document.querySelectorAll('[data-ux-grupo]'));

        const activar = (nombre, foco) => {
            botones.forEach(boton => {
                const activo = boton.dataset.uxPestana === nombre;
                boton.classList.toggle('is-activo', activo);
                boton.setAttribute('aria-selected', activo ? 'true' : 'false');
                boton.tabIndex = activo ? 0 : -1;

                if (activo && foco) {
                    boton.focus();
                }
            });
            paneles.forEach(panel => {
                panel.hidden = panel.dataset.uxGrupo !== nombre;
            });
        };

        const panelDePestana = nombre => ({
            general: 'panel-general-ficha',
            autorizaciones: 'panel-autorizaciones',
            retiro: 'panel-retiro',
            documentos: 'panel-documentos',
            salud: 'panel-salud',
            pie: 'panel-pie',
        }[nombre] || null);

        const pestanaDesdeHash = () => {
            const hash = (window.location.hash || '').replace(/^#/, '');
            if (!hash) return null;
            if (hash === 'panel-autorizaciones') return 'autorizaciones';
            if (hash === 'panel-retiro') return 'retiro';
            if (hash === 'panel-documentos') return 'documentos';
            if (hash === 'panel-pie') return 'pie';
            if (hash === 'panel-salud' || hash === 'panel-medicacion') return 'salud';
            if (hash.indexOf('panel-general') === 0) return 'general';
            return null;
        };

        botones.forEach((boton, indice) => {
            boton.addEventListener('click', () => {
                activar(boton.dataset.uxPestana, false);
                const destino = panelDePestana(boton.dataset.uxPestana);
                if (destino && 'replaceState' in window.history) {
                    window.history.replaceState(null, '', '#' + destino);
                }
            });
            boton.addEventListener('keydown', evento => {
                let destino = null;

                if (evento.key === 'ArrowRight') {
                    destino = (indice + 1) % botones.length;
                } else if (evento.key === 'ArrowLeft') {
                    destino = (indice - 1 + botones.length) % botones.length;
                } else if (evento.key === 'Home') {
                    destino = 0;
                } else if (evento.key === 'End') {
                    destino = botones.length - 1;
                }

                if (destino !== null) {
                    evento.preventDefault();
                    activar(botones[destino].dataset.uxPestana, true);
                }
            });
        });

        const inicial = pestanaDesdeHash() || botones[0].dataset.uxPestana;
        activar(inicial, false);

        // Tras un POST la página recarga con #panel-...: como el panel ya quedó
        // visible, se baja hasta el ancla en vez de quedar arriba del perfil.
        if (window.location.hash) {
            const destino = document.querySelector(window.location.hash);
            if (destino) {
                window.setTimeout(() => destino.scrollIntoView({ block: 'start' }), 30);
            }
        }

        window.addEventListener('hashchange', () => {
            const nombre = pestanaDesdeHash();
            if (nombre) activar(nombre, false);
        });
    });

    // Año escolar: abrir y cerrar la fila de edición de fechas y número.
    document.querySelectorAll('[data-ux-anio-editar]').forEach(boton => {
        const fila = document.getElementById(boton.getAttribute('data-ux-anio-editar') || '');

        if (!fila) {
            return;
        }

        boton.addEventListener('click', () => {
            const abrir = fila.hidden;

            fila.hidden = !abrir;
            boton.setAttribute('aria-expanded', abrir ? 'true' : 'false');

            if (abrir) {
                const campo = fila.querySelector('input[name="anio"]');
                (campo || fila.querySelector('input, button')).focus();
            } else {
                boton.focus();
            }
        });

        const cancelar = fila.querySelector('[data-ux-anio-cancelar]');

        if (cancelar) {
            cancelar.addEventListener('click', () => {
                fila.hidden = true;
                boton.setAttribute('aria-expanded', 'false');
                boton.focus();
            });
        }
    });

    // Cruz de un año que no se puede eliminar: explica el motivo. La CSP de
    // producción bloquea los manejadores onclick en línea.
    document.querySelectorAll('[data-ux-anio-aviso]').forEach(boton => {
        boton.addEventListener('click', () => {
            window.alert(boton.getAttribute('data-ux-anio-aviso') || '');
        });
    });

    // Campos condicionales: el bloque solo aparece cuando el campo indicado
    // tiene uno de los valores (ej. «Restriccion_Madre:Si» o
    // «ParticipaPie:Si,Pendiente»). Al ocultarse por un cambio, se limpian
    // los campos dependientes para no guardar datos de una opción
    // descartada. Sin JS, todo queda visible y el servidor valida igual.
    document.querySelectorAll('[data-ux-condicional]').forEach(bloque => {
        const partes = (bloque.getAttribute('data-ux-condicional') || '').split(':');
        const nombre = (partes[0] || '').trim();
        const aceptados = (partes[1] || '').split(',').map(valor => valor.trim()).filter(Boolean);

        if (!nombre || aceptados.length === 0) {
            return;
        }

        const opciones = Array.from(document.querySelectorAll('input[name="' + nombre + '"]'));

        if (opciones.length === 0) {
            return;
        }

        const visible = () => {
            const marcado = opciones.find(opcion => opcion.checked);
            return marcado !== undefined && aceptados.includes(marcado.value);
        };

        const aplicar = limpiar => {
            const mostrar = visible();
            bloque.hidden = !mostrar;

            if (!mostrar && limpiar) {
                bloque.querySelectorAll('input, textarea, select').forEach(campo => {
                    if (campo.type === 'radio' || campo.type === 'checkbox') {
                        if (campo.checked) {
                            campo.checked = false;
                            campo.dispatchEvent(new Event('change', { bubbles: true }));
                        }
                    } else {
                        campo.value = '';
                    }
                });
            }
        };

        opciones.forEach(opcion => opcion.addEventListener('change', () => aplicar(true)));
        aplicar(false);
    });

    // Ventanas modales de Enfermería: abrir, cerrar y armar el detalle del
    // historial. Van aquí porque la CSP de producción no admite <script> en
    // la vista (VistasSinInlineTests).
    document.querySelectorAll('[data-ux-abrir]').forEach(boton => {
        const dialogo = document.getElementById(boton.getAttribute('data-ux-abrir') || '');

        if (dialogo) {
            boton.addEventListener('click', () => dialogo.showModal());
        }
    });

    document.querySelectorAll('dialog[data-ux-modal]').forEach(dialogo => {
        dialogo.querySelectorAll('[data-ux-cerrar]').forEach(boton => {
            boton.addEventListener('click', () => dialogo.close());
        });

        // El fondo oscuro del <dialog> es el propio elemento: pulsarlo cierra.
        dialogo.addEventListener('click', evento => {
            if (evento.target === dialogo) {
                dialogo.close();
            }
        });
    });

    // Resaltado del tratamiento: envuelve la selección con ** o *.
    document.querySelectorAll('[data-ux-formato]').forEach(boton => {
        boton.addEventListener('click', () => {
            const marca = boton.getAttribute('data-ux-formato') || '';
            const destino = document.getElementById(boton.getAttribute('data-ux-formato-destino') || '');

            if (!destino || !marca) {
                return;
            }

            const inicio = destino.selectionStart ?? destino.value.length;
            const fin = destino.selectionEnd ?? destino.value.length;
            const seleccion = destino.value.slice(inicio, fin);

            destino.setRangeText(marca + (seleccion || 'texto') + marca, inicio, fin, 'end');
            destino.focus();

            if (!seleccion) {
                destino.setSelectionRange(inicio + marca.length, inicio + marca.length + 5);
            }
        });
    });

    const historial = document.getElementById('modal-historial');
    if (historial) {
        const lectura = historial.querySelector('[data-h-lectura]');
        const formulario = historial.querySelector('[data-h-formulario]');
        const editar = historial.querySelector('[data-h-editar]');
        const titulo = historial.querySelector('[data-h-titulo]');
        let registro;

        const mostrarLectura = () => {
            lectura.hidden = false;
            if (formulario) {
                formulario.hidden = true;
                editar.hidden = !registro.atencionId;
            }
            titulo.textContent = registro.tipo === 'Atención' ? 'Detalle de la atención' : 'Detalle de la dosis';
        };

        document.querySelectorAll('[data-ux-ver-detalle]').forEach(boton => {
            boton.addEventListener('click', () => {
                registro = boton.dataset;
                historial.querySelector('[data-h-fecha]').textContent = registro.fecha;
                historial.querySelector('[data-h-por]').textContent = registro.por;
                historial.querySelector('[data-h-motivo-et]').textContent = registro.etiquetaMotivo;
                historial.querySelector('[data-h-motivo]').textContent = registro.motivo;
                historial.querySelector('[data-h-detalle-et]').textContent = registro.etiquetaDetalle;
                historial.querySelector('[data-h-corregida]').hidden = registro.corregida !== 'true';

                const plantilla = document.getElementById(registro.uxVerDetalle);
                historial.querySelector('[data-h-detalle]').replaceChildren(plantilla.content.cloneNode(true));
                mostrarLectura();
                historial.showModal();
            });
        });

        if (formulario) {
            editar.addEventListener('click', () => {
                const motivo = formulario.elements.motivo;
                formulario.elements.atencionId.value = registro.atencionId;
                motivo.value = registro.motivo;
                formulario.elements.tratamiento.value = registro.tratamiento;
                lectura.hidden = true;
                formulario.hidden = false;
                titulo.textContent = 'Editar atención';
                motivo.focus();
            });

            formulario.querySelector('[data-h-cancelar]').addEventListener('click', () => {
                mostrarLectura();
                editar.focus();
            });
        }
    }

    // Fecha y hora del registro: se propone el momento actual para no escribirla
    // a mano en cada atención o dosis. El servidor usa la hora del envío si el
    // campo queda vacío.
    document.querySelectorAll('[data-ux-ahora]').forEach(campo => {
        if (campo.value) {
            return;
        }

        const ahora = new Date();
        const dos = numero => String(numero).padStart(2, '0');

        campo.value = ahora.getFullYear() + '-' + dos(ahora.getMonth() + 1) + '-' + dos(ahora.getDate())
            + 'T' + dos(ahora.getHours()) + ':' + dos(ahora.getMinutes());
    });

    // Imprimir sin manejadores inline: la CSP de producción sólo permite
    // scripts del propio sitio, así que un onclick="window.print()" no corre.
    document.querySelectorAll('[data-ux-imprimir]').forEach(boton => {
        boton.addEventListener('click', () => window.print());
    });

    // Al elegir un funcionario se completa el nombre, sólo si está vacío: nunca
    // pisa lo que la persona ya escribió.
    document.querySelectorAll('[data-ux-nombre-desde]').forEach(select => {
        const destino = document.getElementById(select.getAttribute('data-ux-nombre-desde') || '');

        if (!destino) {
            return;
        }

        select.addEventListener('change', () => {
            const opcion = select.selectedOptions[0];

            if (opcion && !destino.value.trim()) {
                destino.value = opcion.dataset.nombre || '';
            }
        });
    });
    // Mostrar u ocultar la contraseña: el botón con forma de ojo cambia el tipo
    // del campo, para que se pueda comprobar lo escrito antes de enviarlo.
    document.querySelectorAll('[data-ux-ver-clave]').forEach(boton => {
        const campo = document.getElementById(boton.getAttribute('data-ux-ver-clave') || '');

        if (!campo) {
            return;
        }

        const fijar = visible => {
            campo.type = visible ? 'text' : 'password';
            boton.setAttribute('aria-pressed', visible ? 'true' : 'false');
            boton.setAttribute('aria-label', visible ? 'Ocultar contraseña' : 'Mostrar contraseña');
            boton.title = boton.getAttribute('aria-label');
        };

        boton.addEventListener('click', () => fijar(campo.type === 'password'));
        fijar(false);
    });
})();
