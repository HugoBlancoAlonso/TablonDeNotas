// Archivo y papelera: dos listas con las notas que ya no están en ningún tablón.
// Mientras una de ellas está abierta, el tablón se oculta (app.dataset.modo).
import { enviar, alRecibir } from "./puente.js";
import { mostrarAviso } from "./aviso.js";
import { etiquetaFecha } from "./tablon.js";

const app = document.querySelector(".app");
const titulo = document.querySelector(".titulo");
const meta = document.querySelector(".meta");
const barra = document.getElementById("vista-lista-barra");
const cuerpo = document.getElementById("vista-lista-cuerpo");

const DIAS_EN_PAPELERA = 30; // el mismo valor que DiasEnPapelera en MainWindow.xaml.cs
const NOMBRES = { archivo: "Archivo", papelera: "Papelera" };

let actual = ""; // "" (se ve un tablón), "archivo" o "papelera"

export function vistaActual() {
  return actual;
}

// Avisa a la barra lateral para que marque el enlace correcto
function avisarCambio() {
  document.dispatchEvent(new CustomEvent("vistacambiada"));
}

export function abrirVista(nombre) {
  actual = nombre;
  app.dataset.modo = nombre;
  titulo.textContent = NOMBRES[nombre];
  meta.textContent = "Cargando…";
  barra.replaceChildren();
  cuerpo.replaceChildren();
  avisarCambio();
  enviar("lista.pedir", { vista: nombre });
}

export function cerrarVista() {
  if (!actual) return;
  actual = "";
  delete app.dataset.modo;
  avisarCambio();
}

// ---------- Piezas pequeñas ----------
function boton(texto, alHacerClic) {
  const b = document.createElement("button");
  b.type = "button";
  b.className = "btn-vista";
  b.textContent = texto;
  b.addEventListener("click", alHacerClic);
  return b;
}

// Para acciones que no se pueden deshacer: el primer clic pide confirmación y el segundo la ejecuta
function confirmar(b, accion) {
  if (b.dataset.confirmar) {
    accion();
    return;
  }
  const original = b.textContent;
  b.dataset.confirmar = "si";
  b.textContent = "¿Seguro? Pulsa otra vez";
  setTimeout(() => {
    if (!b.isConnected) return;
    b.textContent = original;
    delete b.dataset.confirmar;
  }, 3000);
}

function extractoDe(html) {
  // DOMParser no ejecuta scripts ni carga imágenes: es seguro para leer el texto
  const texto = new DOMParser().parseFromString(html || "", "text/html").body.textContent;
  const limpio = texto.replace(/\s+/g, " ").trim();
  return limpio.length > 160 ? limpio.slice(0, 160) + "…" : limpio;
}

function diasDesde(iso) {
  return Math.floor((Date.now() - new Date(iso).getTime()) / 86400000);
}

function detalle(item, vista) {
  const base = "Tablón " + item.tablonNombre + " · ";
  if (vista === "archivo") return base + "archivada: " + etiquetaFecha(item.cambioEstado);
  const restantes = Math.max(0, DIAS_EN_PAPELERA - diasDesde(item.cambioEstado));
  if (restantes === 0) return base + "se eliminará hoy";
  if (restantes === 1) return base + "se eliminará mañana";
  return base + "se eliminará en " + restantes + " días";
}

// ---------- Tarjetas ----------
function crearTarjeta(item, vista) {
  const nota = item.nota;
  const tarjeta = document.createElement("article");
  tarjeta.className = "tarjeta-nota nota--" + nota.color;
  tarjeta.dataset.id = nota.id;

  const info = document.createElement("div");
  info.className = "tarjeta-info";
  const nombre = document.createElement("h2");
  nombre.className = "tarjeta-titulo";
  nombre.textContent = nota.titulo || "Sin título";
  const extracto = document.createElement("p");
  extracto.className = "tarjeta-extracto";
  extracto.textContent = extractoDe(nota.html);
  const pie = document.createElement("p");
  pie.className = "tarjeta-meta";
  pie.textContent = detalle(item, vista);
  info.append(nombre, extracto, pie);

  const acciones = document.createElement("div");
  acciones.className = "tarjeta-acciones";
  acciones.append(
    boton("Restaurar", () => {
      enviar("nota.restaurar", { id: nota.id, vista });
      mostrarAviso("Nota restaurada en «" + item.tablonNombre + "»");
    })
  );
  if (vista === "papelera") {
    const borrar = boton("Eliminar para siempre", () =>
      confirmar(borrar, () => enviar("nota.eliminar", { id: nota.id, vista }))
    );
    borrar.classList.add("peligro");
    acciones.append(borrar);
  }

  tarjeta.append(info, acciones);
  return tarjeta;
}

function pintar(vista, notas) {
  meta.textContent = notas.length === 1 ? "1 nota" : notas.length + " notas";

  const texto = document.createElement("p");
  texto.textContent =
    vista === "papelera"
      ? "Las notas se eliminan para siempre a los " + DIAS_EN_PAPELERA + " días."
      : "Las notas archivadas no salen en su tablón, pero se conservan.";
  barra.replaceChildren(texto);

  if (vista === "papelera" && notas.length > 0) {
    const vaciar = boton("Vaciar papelera", () => confirmar(vaciar, () => enviar("papelera.vaciar")));
    vaciar.classList.add("peligro");
    barra.append(vaciar);
  }

  if (notas.length === 0) {
    const vacio = document.createElement("p");
    vacio.className = "vista-lista-vacia";
    vacio.textContent =
      vista === "papelera"
        ? "La papelera está vacía."
        : "No hay notas archivadas. Puedes archivar una desde su ventana de edición.";
    cuerpo.replaceChildren(vacio);
    return;
  }
  cuerpo.replaceChildren(...notas.map((item) => crearTarjeta(item, vista)));
}

// ---------- Mensajes de C# ----------
alRecibir("lista.notas", (datos) => {
  if (datos.vista !== actual) return; // ha llegado tarde: ya se ha cambiado de pantalla
  pintar(datos.vista, datos.notas);
});