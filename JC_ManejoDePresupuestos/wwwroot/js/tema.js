(function () {
    'use strict';

    const CLAVE_TEMA = 'tema';
    const CLAVE_SIDEBAR = 'sidebarAbierta';
    const botonTema = document.getElementById('btnModoOscuro');
    const botonSidebar = document.getElementById('btnSidebar');
    const backdrop = document.getElementById('sidebarBackdrop');
    const sidebar = document.getElementById('sidebar');

    function actualizarBotonTema(tema) {
        if (!botonTema) return;
        const oscuro = tema === 'dark';
        botonTema.setAttribute('aria-pressed', oscuro ? 'true' : 'false');
        botonTema.setAttribute('title', oscuro ? 'Activar modo claro' : 'Activar modo oscuro');
        const icono = botonTema.querySelector('i');
        const texto = botonTema.querySelector('span');
        if (icono) icono.className = oscuro ? 'bi bi-sun-fill' : 'bi bi-moon-stars-fill';
        if (texto) texto.textContent = oscuro ? 'Modo claro' : 'Modo oscuro';
    }

    function aplicarTema(tema) {
        document.documentElement.setAttribute('data-theme', tema);
        try {
            localStorage.setItem(CLAVE_TEMA, tema);
        } catch (e) {
            // Si el almacenamiento local no está disponible, el tema sigue funcionando en la sesión.
        }
        actualizarBotonTema(tema);
    }

    function establecerSidebar(abierta, guardar) {
        document.body.classList.toggle('sidebar-abierta', abierta);
        if (botonSidebar) {
            botonSidebar.setAttribute('aria-expanded', abierta ? 'true' : 'false');
            const icono = botonSidebar.querySelector('i');
            if (icono) icono.className = abierta ? 'bi bi-x-lg' : 'bi bi-list';
        }
        if (guardar) {
            try {
                localStorage.setItem(CLAVE_SIDEBAR, abierta ? 'true' : 'false');
            } catch (e) { }
        }
    }

    function marcarEnlaceActivo() {
        if (!sidebar) return;
        const ruta = window.location.pathname.replace(/\/+$/, '').toLowerCase();
        const enlaces = sidebar.querySelectorAll('.sidebar-nav .nav-link');
        let mejor = null;
        let mejorLongitud = 0;
        enlaces.forEach(function (enlace) {
            const destino = (enlace.getAttribute('href') || '').replace(/\/+$/, '').toLowerCase();
            if (destino && (ruta === destino || ruta.indexOf(destino + '/') === 0) && destino.length > mejorLongitud) {
                mejor = enlace;
                mejorLongitud = destino.length;
            }
        });
        if (mejor) mejor.classList.add('active');
    }

    if (botonTema) {
        actualizarBotonTema(document.documentElement.getAttribute('data-theme') || 'dark');
        botonTema.addEventListener('click', function () {
            const tema = document.documentElement.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
            aplicarTema(tema);
        });
    }

    let estadoInicial = window.innerWidth >= 992;
    try {
        const guardado = localStorage.getItem(CLAVE_SIDEBAR);
        if (guardado === 'true' || guardado === 'false') estadoInicial = guardado === 'true';
    } catch (e) { }
    establecerSidebar(estadoInicial, false);

    if (botonSidebar) {
        botonSidebar.addEventListener('click', function () {
            establecerSidebar(!document.body.classList.contains('sidebar-abierta'), true);
        });
    }

    if (backdrop) {
        backdrop.addEventListener('click', function () {
            establecerSidebar(false, true);
        });
    }

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && document.body.classList.contains('sidebar-abierta')) {
            establecerSidebar(false, true);
        }
    });

    if (sidebar) {
        sidebar.querySelectorAll('a').forEach(function (enlace) {
            enlace.addEventListener('click', function () {
                if (window.innerWidth < 992) establecerSidebar(false, true);
            });
        });
    }

    marcarEnlaceActivo();
})();
