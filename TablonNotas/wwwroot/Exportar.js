// Exportar el tablón abierto a una imagen PNG o a un PDF.
// Aquí solo se elige el formato y se prepara la página; C# hace la captura y guarda el archivo (MainWindow.Exportar.cs).
import { tablon, numero } from "./tablon.js";
import { enviar, alRecibir } from "./puente.js";
import { mostrarAviso } from "./aviso.js";

const raiz = document.documentElement;
const ANCHO_MINIMO = 640; // aunque el tablón tenga una sola nota, la imagen no sale diminuta
const ALTO_MINIMO = 320;
const SOBRA = 12;         // un poco de aire a la derecha y abajo de la última nota

// ---------- Elegir el formato ----------
const dialogo = document.createElement("dialog");
dialogo.className = "exportar";
dialogo.setAttribute("aria-labelledby", "exportar-titulo");
dialogo.innerHTML = `
  <h2 id="exportar-titulo">Exportar tablón</h2>
  <p class="exportar-ayuda">Se guarda el tablón entero, aunque no quepa en la ventana.</p>
  <div class="exportar-formatos">
    <button type="button" class="exportar-formato" data-formato="png"><strong>Imagen (PNG)</strong><span>Para compartirlo o pegarlo en otro sitio</span></button>
    <button type="button" class="exportar-formato" data-formato="pdf"><strong>Documento (PDF)</strong><span>Para guardarlo o imprimirlo</span></button>
  </div>
  <div class="exportar-pie"><button type="button" class="exportar-cancelar">Cancelar</button></div>`;
document.body.append(dialogo);

document.getElementById("btn-exportar").addEventListener("click", () => dialogo.showModal());
dialogo.querySelector(".exportar-cancelar").addEventListener("click", () => dialogo.close());
dialogo.addEventListener("click", (evento) => {
  if (evento.target === dialogo) dialogo.close(); // clic fuera de la ventana
});
dialogo.addEventListener("click", (evento) => {
  const boton = evento.target.closest(".exportar-formato");
  if (!boton) return;
  dialogo.close();
  enviar("tablon.exportar", {
    formato: boton.dataset.formato,
    nombre: document.querySelector(".titulo").textContent.trim(),
  });
});

// ---------- Preparar la página para la captura ----------
const siguienteFotograma = () => new Promise((resolver) => requestAnimationFrame(() => resolver()));
let seguridad = 0;

function salirDelModoExportar() {
  clearTimeout(seguridad);
  delete raiz.dataset.exportando;
  tablon.style.removeProperty("--exp-ancho");
  tablon.style.removeProperty("--exp-alto");
}

alRecibir("exportar.preparar", async () => {
  const notas = [...tablon.querySelectorAll(".nota")];
  if (notas.length === 0) {
    enviar("exportar.medidas", { error: "Este tablón no tiene notas que exportar." });
    return;
  }

  // Hasta dónde llegan las notas, en celdas. Se usa la posición real (colIdeal), no la que se ajustó al ancho de la ventana
  const celda = parseFloat(getComputedStyle(raiz).getPropertyValue("--celda"));
  let columnas = 0;
  let filas = 0;
  for (const nota of notas) {
    const col = nota.dataset.colIdeal ? Number(nota.dataset.colIdeal) : numero(nota, "--col");
    columnas = Math.max(columnas, col - 1 + numero(nota, "--ancho"));
    filas = Math.max(filas, numero(nota, "--fila") - 1 + numero(nota, "--alto"));
  }

  tablon.style.setProperty("--exp-ancho", Math.max(ANCHO_MINIMO, columnas * celda + SOBRA) + "px");
  tablon.style.setProperty("--exp-alto", Math.max(ALTO_MINIMO, filas * celda + SOBRA) + "px");
  raiz.dataset.exportando = "true"; // ver style.css: sin barra lateral, sin botones, tablón a tamaño completo
  seguridad = setTimeout(salirDelModoExportar, 60000); // por si C# no contestara nunca, la página no se queda así

  // Se espera a que la página se redibuje y a que las notas vuelvan a su sitio real tras el cambio de ancho
  window.scrollTo(0, 0);
  await siguienteFotograma();
  await siguienteFotograma();
  await new Promise((resolver) => setTimeout(resolver, 150));

  const caja = document.querySelector(".principal").getBoundingClientRect();
  enviar("exportar.medidas", { ancho: Math.ceil(caja.width), alto: Math.ceil(caja.height) });
});

alRecibir("exportar.terminar", salirDelModoExportar);
alRecibir("exportar.resultado", (datos) => mostrarAviso(datos.mensaje, null, datos.ok ? 4000 : 8000));