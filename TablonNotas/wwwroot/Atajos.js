// Atajos de teclado globales. Los que ya existían viven en su archivo:
//   Ctrl+K          buscar (busqueda.js)
//   Ctrl+Mayús+B    mostrar u ocultar la barra lateral (barra.js)
//   Ctrl+Intro      aceptar en el editor de nota (editor.js)
//   Esc             cancelar / cerrar la ventana abierta
// Aquí se añaden los que solo "pulsan" un botón que ya existe.

function hayVentanaAbierta() {
  return document.querySelector("dialog[open]") !== null;
}

function escribiendo(evento) {
  const el = evento.target;
  return el.isContentEditable || el.tagName === "INPUT" || el.tagName === "TEXTAREA";
}

document.addEventListener("keydown", (evento) => {
  if (!evento.ctrlKey || evento.altKey || evento.metaKey) return;
  const tecla = evento.key.toLowerCase();

  // Ctrl+, abre los ajustes (también con otra ventana cerrada, nunca encima de otra)
  if (tecla === "," && !evento.shiftKey && !hayVentanaAbierta()) {
    evento.preventDefault();
    document.getElementById("btn-ajustes").click();
    return;
  }
  // Ctrl+N crea una nota nueva
  if (tecla === "n" && !evento.shiftKey && !hayVentanaAbierta() && !escribiendo(evento)) {
    evento.preventDefault();
    document.getElementById("btn-nueva-nota").click();
    return;
  }
  // Ctrl+Mayús+D alterna claro / oscuro
  if (tecla === "d" && evento.shiftKey && !hayVentanaAbierta()) {
    evento.preventDefault();
    document.getElementById("btn-tema").click();
  }
});