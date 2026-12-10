/* =========================================================
   KRÒ Training - componentes comunes de interfaz
   1. Ventanas emergentes uniformes:
        KRO.confirmar(mensaje, opciones) -> Promise<boolean>
        KRO.avisar(mensaje, opciones)    -> Promise<void>
      y confirmación declarativa con el atributo data-confirmar="¿Mensaje?"
      en un <form>, un <button>/<input type=submit> o un <a>.
   2. Paginación de 10 filas: <table data-paginar> (o data-paginar="15").
      Si otro script oculta filas (atributo hidden), debe llamar a
      KRO.repaginar(tabla) para recalcular las páginas.
   3. Botón Volver: <a data-volver href="/ruta-alternativa">.
   ========================================================= */
(function () {
    "use strict";

    var KRO = window.KRO = window.KRO || {};

    /* ---------- 1. Ventanas emergentes ---------- */

    var dialogo = null;

    function crearDialogo() {
        if (dialogo) return dialogo;

        var overlay = document.createElement("div");
        overlay.className = "kro-modal-overlay";
        overlay.id = "kroDialogo";
        overlay.setAttribute("role", "dialog");
        overlay.setAttribute("aria-modal", "true");
        overlay.setAttribute("aria-labelledby", "kroDialogoTitulo");
        overlay.setAttribute("aria-describedby", "kroDialogoMensaje");
        overlay.hidden = true;
        overlay.innerHTML =
            '<div class="kro-modal">' +
            '  <div class="kro-modal-icon" aria-hidden="true"></div>' +
            '  <div class="kro-card-title" id="kroDialogoTitulo"></div>' +
            '  <p id="kroDialogoMensaje"></p>' +
            '  <div class="kro-modal-actions">' +
            '    <button type="button" class="kro-btn kro-btn-outline" data-accion="cancelar">Cancelar</button>' +
            '    <button type="button" class="kro-btn kro-btn-alert" data-accion="aceptar">Aceptar</button>' +
            '  </div>' +
            '</div>';
        document.body.appendChild(overlay);

        dialogo = {
            overlay: overlay,
            icono: overlay.querySelector(".kro-modal-icon"),
            titulo: overlay.querySelector("#kroDialogoTitulo"),
            mensaje: overlay.querySelector("#kroDialogoMensaje"),
            cancelar: overlay.querySelector('[data-accion="cancelar"]'),
            aceptar: overlay.querySelector('[data-accion="aceptar"]'),
            resolver: null,
            foco: null
        };

        function cerrar(resultado) {
            if (overlay.hidden) return;
            overlay.hidden = true;
            document.body.classList.remove("kro-modal-abierto");
            var resolver = dialogo.resolver;
            dialogo.resolver = null;
            if (dialogo.foco && typeof dialogo.foco.focus === "function") dialogo.foco.focus();
            if (resolver) resolver(resultado);
        }

        dialogo.cerrar = cerrar;
        dialogo.cancelar.addEventListener("click", function () { cerrar(false); });
        dialogo.aceptar.addEventListener("click", function () { cerrar(true); });
        overlay.addEventListener("click", function (e) { if (e.target === overlay) cerrar(false); });
        document.addEventListener("keydown", function (e) {
            if (overlay.hidden) return;
            if (e.key === "Escape") { e.preventDefault(); cerrar(false); }
            if (e.key === "Tab") {
                // Mantiene el foco dentro de la ventana.
                var botones = [dialogo.cancelar, dialogo.aceptar].filter(function (b) { return !b.hidden; });
                var i = botones.indexOf(document.activeElement);
                e.preventDefault();
                botones[(i + (e.shiftKey ? botones.length - 1 : 1)) % botones.length].focus();
            }
        });

        return dialogo;
    }

    function abrir(mensaje, opciones, esConfirmacion) {
        var d = crearDialogo();
        opciones = opciones || {};

        // Si había otra ventana abierta, se cierra como cancelada.
        if (d.resolver) d.cerrar(false);

        var peligro = opciones.peligro !== false;
        d.icono.textContent = opciones.icono || (esConfirmacion ? "⚠️" : "ℹ️");
        d.titulo.textContent = opciones.titulo || (esConfirmacion ? "Confirmar acción" : "Aviso");
        d.mensaje.textContent = mensaje || "";
        d.aceptar.textContent = opciones.aceptar || (esConfirmacion ? "Sí, continuar" : "Entendido");
        d.aceptar.className = "kro-btn " + (esConfirmacion && peligro ? "kro-btn-alert" : "kro-btn-primary");
        d.cancelar.textContent = opciones.cancelar || "Cancelar";
        d.cancelar.hidden = !esConfirmacion;

        d.foco = document.activeElement;
        d.overlay.hidden = false;
        document.body.classList.add("kro-modal-abierto");
        (esConfirmacion ? d.cancelar : d.aceptar).focus();

        return new Promise(function (resolve) { d.resolver = resolve; });
    }

    KRO.confirmar = function (mensaje, opciones) { return abrir(mensaje, opciones, true); };
    KRO.avisar = function (mensaje, opciones) { return abrir(mensaje, opciones, false).then(function () { }); };

    function opcionesDe(el) {
        return {
            titulo: el.getAttribute("data-confirmar-titulo") || undefined,
            aceptar: el.getAttribute("data-confirmar-aceptar") || undefined,
            peligro: el.getAttribute("data-confirmar-peligro") !== "false"
        };
    }

    // Botones/enlaces con data-confirmar (incluye botones de envío dentro de un formulario).
    document.addEventListener("click", function (e) {
        var el = e.target.closest ? e.target.closest("[data-confirmar]") : null;
        if (!el || el.tagName === "FORM") return;
        if (el.dataset.kroConfirmado === "1") { delete el.dataset.kroConfirmado; return; }

        e.preventDefault();
        e.stopPropagation();

        KRO.confirmar(el.getAttribute("data-confirmar"), opcionesDe(el)).then(function (ok) {
            if (!ok) return;
            if (el.tagName === "A") {
                window.location.href = el.href;
                return;
            }
            var form = el.form || el.closest("form");
            if (form) {
                form.dataset.kroConfirmado = "1";
                if (typeof form.requestSubmit === "function") form.requestSubmit(el);
                else { el.dataset.kroConfirmado = "1"; el.click(); }
            }
        });
    }, true);

    // Formularios con data-confirmar.
    document.addEventListener("submit", function (e) {
        var form = e.target;
        if (!form || form.tagName !== "FORM") return;
        if (form.dataset.kroConfirmado === "1") { delete form.dataset.kroConfirmado; return; }
        if (!form.hasAttribute("data-confirmar")) return;

        e.preventDefault();
        var boton = e.submitter || null;
        KRO.confirmar(form.getAttribute("data-confirmar"), opcionesDe(form)).then(function (ok) {
            if (!ok) return;
            form.dataset.kroConfirmado = "1";
            if (typeof form.requestSubmit === "function") form.requestSubmit(boton && boton.form === form ? boton : undefined);
            else form.submit();
        });
    }, true);

    /* ---------- 2. Paginación ---------- */

    var OCULTA = "kro-fila-fuera-de-pagina";

    function filasDe(tabla) {
        var cuerpos = tabla.tBodies;
        var filas = [];
        for (var b = 0; b < cuerpos.length; b++) {
            for (var r = 0; r < cuerpos[b].rows.length; r++) {
                var fila = cuerpos[b].rows[r];
                if (fila.hasAttribute("data-no-paginar")) continue;
                filas.push(fila);
            }
        }
        return filas;
    }

    function boton(texto, pagina, actual, etiqueta) {
        var b = document.createElement("button");
        b.type = "button";
        b.className = "kro-page-btn" + (pagina === actual && !etiqueta ? " kro-page-btn-active" : "");
        b.textContent = texto;
        b.dataset.pagina = String(pagina);
        if (etiqueta) b.setAttribute("aria-label", etiqueta);
        if (pagina === actual && !etiqueta) b.setAttribute("aria-current", "page");
        return b;
    }

    function numerosVisibles(actual, total) {
        // 1 … actual-1 actual actual+1 … total
        var paginas = [];
        for (var p = 1; p <= total; p++) {
            if (p === 1 || p === total || Math.abs(p - actual) <= 1) paginas.push(p);
            else if (paginas[paginas.length - 1] !== "…") paginas.push("…");
        }
        return paginas;
    }

    function pintar(tabla, pagina) {
        var porPagina = parseInt(tabla.getAttribute("data-paginar"), 10) || 10;
        var todas = filasDe(tabla);
        var visibles = todas.filter(function (f) { return !f.hidden; });
        var total = Math.max(1, Math.ceil(visibles.length / porPagina));
        pagina = Math.min(Math.max(1, pagina || 1), total);
        tabla.dataset.paginaActual = String(pagina);

        todas.forEach(function (f) { f.classList.remove(OCULTA); f.style.removeProperty("display"); });
        visibles.forEach(function (f, i) {
            var dentro = i >= (pagina - 1) * porPagina && i < pagina * porPagina;
            if (!dentro) { f.classList.add(OCULTA); f.style.display = "none"; }
        });

        var nav = tabla._kroNav;
        if (!nav) {
            nav = document.createElement("nav");
            nav.className = "kro-paginacion";
            nav.setAttribute("aria-label", "Paginación");
            var ancla = tabla.closest(".kro-table-container, .table-responsive, .kro-clients-table-wrapper") || tabla;
            ancla.parentNode.insertBefore(nav, ancla.nextSibling);
            nav.addEventListener("click", function (e) {
                var b = e.target.closest("button[data-pagina]");
                if (!b || b.disabled) return;
                pintar(tabla, parseInt(b.dataset.pagina, 10));
                var arriba = tabla.getBoundingClientRect().top;
                if (arriba < 0) tabla.scrollIntoView({ block: "start" });
            });
            tabla._kroNav = nav;
        }

        nav.innerHTML = "";
        if (visibles.length <= porPagina) { nav.hidden = true; return; }
        nav.hidden = false;

        var anterior = boton("‹ Anterior", pagina - 1, pagina, "Página anterior");
        anterior.disabled = pagina === 1;
        nav.appendChild(anterior);

        numerosVisibles(pagina, total).forEach(function (p) {
            if (p === "…") {
                var s = document.createElement("span");
                s.className = "kro-page-ellipsis";
                s.textContent = "…";
                nav.appendChild(s);
            } else {
                nav.appendChild(boton(String(p), p, pagina));
            }
        });

        var siguiente = boton("Siguiente ›", pagina + 1, pagina, "Página siguiente");
        siguiente.disabled = pagina === total;
        nav.appendChild(siguiente);

        var info = document.createElement("div");
        info.className = "kro-paginacion-info";
        var desde = (pagina - 1) * porPagina + 1;
        var hasta = Math.min(pagina * porPagina, visibles.length);
        info.textContent = "Mostrando " + desde + "–" + hasta + " de " + visibles.length + " registros";
        nav.appendChild(info);
    }

    KRO.repaginar = function (tabla, pagina) {
        if (!tabla) return;
        pintar(tabla, pagina || 1);
    };

    function iniciarPaginacion() {
        document.querySelectorAll("table[data-paginar]").forEach(function (t) { pintar(t, 1); });
    }

    /* ---------- 3. Botón Volver ---------- */

    document.addEventListener("click", function (e) {
        var a = e.target.closest ? e.target.closest("a[data-volver]") : null;
        if (!a) return;
        // Vuelve a la pantalla anterior si se llegó desde la misma aplicación; si no, usa el enlace alternativo.
        var mismoSitio = document.referrer && document.referrer.indexOf(window.location.origin) === 0;
        var esMismaPagina = document.referrer && document.referrer.split("#")[0] === window.location.href.split("#")[0];
        if (mismoSitio && !esMismaPagina && window.history.length > 1) {
            e.preventDefault();
            window.history.back();
        }
    });

    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", iniciarPaginacion);
    else iniciarPaginacion();
})();
