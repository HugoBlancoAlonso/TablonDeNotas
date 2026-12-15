// Búsqueda de texto: el campo de la barra lateral (también con Ctrl+K).
// Los resultados se muestran en la pantalla de Resultados de vistas.js.
import { enviar } from "./puente.js";
import { tablon } from "./tablon.js";
import { abrirBusqueda, cerrarVista, vistaActual } from "./vistas.js";

const campo = document.getElementById("campo-busqueda");
const app = document.querySelector(".app");

const MINIMO = 2; // letras mínimas para buscar
let temporizador = null;

function buscar() {
  clearTimeout(temporizador);
  const consulta = campo.value.trim();

  if (consulta.length >= MINIMO) {
    abrirBusqueda(consulta);
    return;
  }
  // Campo vacío o demasiado corto: se vuelve al tablón (se recarga, por si algo ha cambiado mientras tanto)
  if (vistaActual() === "busqueda") {
    cerrarVista();
    enviar("tablon.abrir", { id: tablon.dataset.id });
  }
}

// Se espera un momento después de la última tecla para no buscar con cada letra
campo.addEventListener("input", () => {
  clearTimeout(temporizador);
  temporizador = setTimeout(buscar, 250);
});

campo.addEventListener("keydown", (evento) => {
  if (evento.key === "Enter") {
    evento.preventDefault();
    buscar();
  } else if (evento.key === "Escape") {
    campo.value = "";
    buscar();
    campo.blur();
  }
});

// Ctrl+K lleva el cursor al buscador (y muestra la barra lateral si estaba oculta)
document.addEventListener("keydown", (evento) => {
  if (!((evento.ctrlKey || evento.metaKey) && evento.key.toLowerCase() === "k")) return;
  if (document.querySelector("dialog[open]")) return; // con el editor abierto no se toca
  evento.preventDefault();
  if (app.dataset.barra) document.getElementById("btn-barra").click();
  campo.focus();
  campo.select();
});

// Si se pasa a otra pantalla (Archivo, Papelera, un tablón), el campo se vacía
document.addEventListener("vistacambiada", () => {
  if (vistaActual() !== "busqueda") campo.value = "";
});