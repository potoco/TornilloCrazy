(() => {
    'use strict';

    const paneles = document.getElementById('producto-paneles');
    let solicitud;

    history.replaceState({ productoEdit: true }, '', location.href);

    function marcarSeleccion(url) {
        const productoId = new URL(url, location.href).searchParams.get('productoId');
        paneles.querySelectorAll('tr[data-producto-id]').forEach(fila => {
            fila.classList.toggle('table-primary', fila.dataset.productoId === productoId);
        });
    }

    async function cargarProducto(url, actualizarHistorial) {
        solicitud?.abort();
        solicitud = new AbortController();
        const actual = document.getElementById('producto-editor');
        actual?.setAttribute('aria-busy', 'true');

        try {
            const respuesta = await fetch(url, {
                signal: solicitud.signal,
                headers: {
                    Accept: 'text/html',
                    'X-Requested-With': 'XMLHttpRequest'
                }
            });

            if (!respuesta.ok) {
                throw new Error(`HTTP ${respuesta.status}`);
            }

            const documento = new DOMParser().parseFromString(await respuesta.text(), 'text/html');
            const reemplazo = documento.getElementById('producto-editor');
            if (!reemplazo) {
                throw new Error('La respuesta no contiene el panel de producto.');
            }

            actual.replaceWith(reemplazo);
            reemplazo.removeAttribute('aria-busy');
            marcarSeleccion(url);

            if (actualizarHistorial) {
                history.pushState({ productoEdit: true }, '', url);
            }
        } catch (error) {
            if (error.name === 'AbortError') return;
            actual?.removeAttribute('aria-busy');
            location.assign(url);
        }
    }

    paneles.addEventListener('click', event => {
        const enlace = event.target.closest('a.producto-seleccionar');
        if (!enlace || event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;

        event.preventDefault();
        const url = new URL(enlace.href, location.href);
        if (url.href === location.href) return;
        cargarProducto(url.href, true);
    });

    window.addEventListener('popstate', () => cargarProducto(location.href, false));
})();
