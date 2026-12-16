// Tema (claro u oscuro) y estilo (clásico o moderno).
// Los colores y las formas no están aquí: viven en las variables de style.css.
// Este archivo solo cambia los atributos data-tema y data-estilo de <html>.
//
// Las preferencias las guarda C# (ajustes.json). Al cargar la página, C# las deja en window.AJUSTES,
// y el script del <head> de index.html las aplica antes de pintar para que no haya parpadeo.
import { enviar } from "./puente.js";

const ajustes = window.AJUSTES || {};
let temaElegido = ajustes.tema === "claro" || ajustes.tema === "oscuro" ? ajustes.tema : "sistema";
let estiloElegido = ajustes.estilo === "moderno" ? "moderno" : "clasico";

const raiz = document.documentElement;
const boton = document.getElementById("btn-tema");
const sistema = window.matchMedia("(prefers-color-scheme: dark)");

export function preferenciaTema() {
  return temaElegido; // "claro", "oscuro" o "sistema"
}

export function preferenciaEstilo() {
  return estiloElegido; // "clasico" o "moderno"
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
  // C# ajusta la barra de título y el fondo de la ventana de Windows al tema que se está viendo
  enviar("ventana.tema", { oscuro: tema === "oscuro" });
}

// Al cambiar, los colores y las formas se mezclan suavemente durante un instante
function animarCambio() {
  raiz.classList.add("cambiando-tema");
  setTimeout(() => raiz.classList.remove("cambiando-tema"), 300);
}

export function ponerTema(preferencia) {
  temaElegido = preferencia;
  enviar("ajustes.guardar", { tema: preferencia });
  animarCambio();
  aplicarTema(temaEfectivo(preferencia));
}

export function ponerEstilo(estilo) {
  estiloElegido = estilo;
  enviar("ajustes.guardar", { estilo });
  animarCambio();
  raiz.dataset.estilo = estilo;
}

// El botón de la barra lateral alterna entre claro y oscuro
boton.addEventListener("click", () => ponerTema(temaActual() === "oscuro" ? "claro" : "oscuro"));

// Con la preferencia "sistema", se sigue el tema de Windows aunque cambie con la app abierta
sistema.addEventListener("change", () => {
  if (temaElegido !== "sistema") return;
  animarCambio();
  aplicarTema(temaEfectivo("sistema"));
});

aplicarTema(temaActual()); // pone bien el texto del botón y avisa a C# del tema que se ve
raiz.dataset.estilo = estiloElegido;