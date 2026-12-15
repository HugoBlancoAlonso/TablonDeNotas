// Tema (claro u oscuro) y estilo (clásico o moderno).
// Los colores y las formas no están aquí: viven en las variables de style.css.
// Este archivo solo cambia los atributos data-tema y data-estilo de <html>.
// Lo guardado se aplica antes de pintar, con un pequeño script en el <head> de index.html.
const CLAVE_TEMA = "tema";       // "claro", "oscuro" o "sistema" (el de Windows)
const CLAVE_ESTILO = "estilo";   // "clasico" o "moderno"
const raiz = document.documentElement;
const boton = document.getElementById("btn-tema");
const sistema = window.matchMedia("(prefers-color-scheme: dark)");

// Las preferencias se guardan en el navegador de la app. Más adelante pasarán a los ajustes de C#.
function leer(clave) {
  try { return localStorage.getItem(clave); } catch { return null; }
}
function guardar(clave, valor) {
  try { localStorage.setItem(clave, valor); } catch { /* sin almacenamiento: no pasa nada */ }
}

export function preferenciaTema() {
  const tema = leer(CLAVE_TEMA);
  return tema === "claro" || tema === "oscuro" ? tema : "sistema";
}

export function preferenciaEstilo() {
  return leer(CLAVE_ESTILO) === "moderno" ? "moderno" : "clasico";
}

function temaEfectivo(preferencia) {
  if (preferencia === "sistema") return sistema.matches ? "oscuro" : "claro";
  return preferencia;
}

function temaActual() {
  return raiz.dataset.tema === "oscuro" ? "oscuro" : "claro";
}

function aplicarTema(tema) {
  raiz.dataset.tema = tema;
  boton.textContent = tema === "oscuro" ? "Modo claro" : "Modo oscuro";
}

// Al cambiar, los colores y las formas se mezclan suavemente durante un instante
function animarCambio() {
  raiz.classList.add("cambiando-tema");
  setTimeout(() => raiz.classList.remove("cambiando-tema"), 300);
}

export function ponerTema(preferencia) {
  guardar(CLAVE_TEMA, preferencia);
  animarCambio();
  aplicarTema(temaEfectivo(preferencia));
}

export function ponerEstilo(estilo) {
  guardar(CLAVE_ESTILO, estilo);
  animarCambio();
  raiz.dataset.estilo = estilo;
}

// El botón de la barra lateral alterna entre claro y oscuro
boton.addEventListener("click", () => ponerTema(temaActual() === "oscuro" ? "claro" : "oscuro"));

// Con la preferencia "sistema", se sigue el tema de Windows aunque cambie con la app abierta
sistema.addEventListener("change", () => {
  if (preferenciaTema() !== "sistema") return;
  animarCambio();
  aplicarTema(temaEfectivo("sistema"));
});

aplicarTema(temaActual()); // pone bien el texto del botón
raiz.dataset.estilo = preferenciaEstilo();