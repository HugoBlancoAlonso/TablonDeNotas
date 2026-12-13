// Barra lateral: lista de tablones. Crear, renombrar, borrar y cambiar de tablón.
// Los tablones viven en C#: aquí solo se pintan y se avisa de lo que el usuario pide.
import { enviar, alRecibir } from "./puente.js";
import { mostrarAviso } from "./aviso.js";
import { abrirVista, cerrarVista, vistaActual } from "./vistas.js";

const lista = document.getElementById("lista-tablones");
const botonNuevo = document.getElementById("btn-nuevo-tablon");
const titulo = document.querySelector(".titulo");

let tablones = []; // [{ id, nombre, notas }]
let activo = "";   // id del tablón abierto

const ICONO_LAPIZ = '<svg viewBox="0 0 16 16" aria-hidden="true"><path d="M3 13l.5-2.5L11 3l2 2-7.5 7.5L3 13zM9.5 4.5l2 2"/></svg>';
const ICONO_PAPELERA = '<svg viewBox="0 0 16 16" aria-hidden="true"><path d="M3 4.5h10M6.5 4.5V3h3v1.5M4.5 4.5l.5 8.5h6l.5-8.5M7 7v4M9 7v4"/></svg>';

// ---------- Pintar la lista ----------
function botonAccion(etiqueta, icono, alHacerClic) {
  const boton = document.createElement("button");
  boton.type = "button";
  boton.className = "tablon-accion";
  boton.title = etiqueta;
  boton.setAttribute("aria-label", etiqueta);
  boton.innerHTML = icono;
  boton.addEventListener("click", alHacerClic);
  return boton;
}

function crearItem(tablon) {
  const fila = document.createElement("div");
  fila.className = "tablon-item";
  fila.dataset.id = tablon.id;

  const abrir = document.createElement("button");
  abrir.type = "button";
  abrir.className = "enlace tablon-nombre";
  abrir.textContent = tablon.nombre;
  abrir.title = tablon.nombre;
  if (tablon.id === activo && !vistaActual()) abrir.setAttribute("aria-current", "page");
  abrir.addEventListener("click", () => {
    if (tablon.id !== activo || vistaActual()) enviar("tablon.abrir", { id: tablon.id }); // desde Archivo o Papelera, vuelve al tablón
  });

  const editar = botonAccion("Renombrar " + tablon.nombre, ICONO_LAPIZ, () => renombrar(fila, tablon));
  const borrar = botonAccion("Eliminar " + tablon.nombre, ICONO_PAPELERA, () => pedirBorrado(borrar, tablon));
  borrar.classList.add("peligro");
  if (tablones.length === 1) {
    borrar.disabled = true; // tiene que quedar siempre un tablón
    borrar.title = "No se puede eliminar el último tablón";
  }

  fila.append(abrir, editar, borrar);
  return fila;
}

function pintar() {
  lista.replaceChildren(...tablones.map(crearItem));
}

// Solo cambia cuál está marcado, sin repintar (no interrumpe un cambio de nombre en curso)
function marcarActivo() {
  const vista = vistaActual();
  lista.querySelectorAll(".tablon-item").forEach((fila) => {
    const boton = fila.querySelector(".tablon-nombre");
    if (!boton) return;
    if (!vista && fila.dataset.id === activo) boton.setAttribute("aria-current", "page");
    else boton.removeAttribute("aria-current");
  });
  // Los enlaces de Archivo y Papelera
  document.querySelectorAll("[data-ver]").forEach((enlace) => {
    if (enlace.dataset.ver === vista) enlace.setAttribute("aria-current", "page");
    else enlace.removeAttribute("aria-current");
  });
}

// ---------- Campo de texto para el nombre (sirve para crear y para renombrar) ----------
// Enter o salir del campo: acepta. Esc: cancela.
function campoNombre(valor, alAceptar, alCancelar) {
  const campo = document.createElement("input");
  campo.type = "text";
  campo.className = "tablon-campo";
  campo.value = valor;
  campo.maxLength = 60;
  campo.placeholder = "Nombre del tablón";
  campo.setAttribute("aria-label", "Nombre del tablón");

  let terminado = false;
  const terminar = (aceptar) => {
    if (terminado) return;
    terminado = true;
    const nombre = campo.value.trim();
    if (aceptar && nombre) {
      campo.disabled = true; // se queda así hasta que C# responda con la lista nueva
      alAceptar(nombre);
    } else {
      alCancelar();
    }
  };

  campo.addEventListener("keydown", (evento) => {
    if (evento.key === "Enter") { evento.preventDefault(); terminar(true); }
    if (evento.key === "Escape") { evento.preventDefault(); terminar(false); }
  });
  campo.addEventListener("blur", () => terminar(true));
  return campo;
}

// ---------- Crear ----------
botonNuevo.addEventListener("click", () => {
  if (lista.querySelector(".tablon-campo")) return; // ya hay un campo abierto

  const fila = document.createElement("div");
  fila.className = "tablon-item";
  const campo = campoNombre(
    "",
    (nombre) => enviar("tablon.crear", { nombre }),
    () => fila.remove()
  );
  fila.append(campo);
  lista.append(fila);
  fila.scrollIntoView({ block: "nearest" });
  campo.focus();
});

// ---------- Renombrar ----------
function renombrar(fila, tablon) {
  if (lista.querySelector(".tablon-campo")) return;

  const campo = campoNombre(
    tablon.nombre,
    (nombre) => {
      if (nombre === tablon.nombre) pintar(); // sin cambios
      else enviar("tablon.renombrar", { id: tablon.id, nombre });
    },
    () => pintar()
  );
  fila.replaceChildren(campo);
  campo.focus();
  campo.select();
}

// ---------- Eliminar: pide confirmación con un segundo clic ----------
function pedirBorrado(boton, tablon) {
  if (boton.dataset.confirmar) {
    enviar("tablon.eliminar", { id: tablon.id });
    return;
  }

  const original = boton.innerHTML;
  const detalle = tablon.notas === 1 ? "su nota" : "sus " + tablon.notas + " notas";
  boton.dataset.confirmar = "si";
  boton.classList.add("confirmando");
  boton.textContent = "¿Seguro?";
  boton.title = "Se borrará el tablón y " + detalle + ". Pulsa otra vez para confirmar";

  setTimeout(() => {
    if (!boton.isConnected) return;
    boton.innerHTML = original;
    boton.classList.remove("confirmando");
    delete boton.dataset.confirmar;
    boton.title = "Eliminar " + tablon.nombre;
  }, 3000);
}

// ---------- Mensajes de C# ----------
alRecibir("tablones.lista", (datos) => {
  tablones = datos.tablones;
  activo = datos.activo;
  pintar();
  // Si se ha renombrado el tablón abierto, el título de arriba se actualiza
  const abierto = tablones.find((t) => t.id === activo);
  if (abierto && !vistaActual()) titulo.textContent = abierto.nombre;
});

alRecibir("tablon.cargar", (datos) => {
  activo = datos.tablonId;
  cerrarVista(); // si estaba abierto Archivo o Papelera, se vuelve al tablón
  marcarActivo();
});

alRecibir("error", (datos) => {
  mostrarAviso(datos.mensaje);
  pintar(); // quita campos a medias, si los hay
});

// ---------- Mostrar y ocultar la barra lateral ----------
const app = document.querySelector(".app");
const barra = document.getElementById("barra");
const botonBarra = document.getElementById("btn-barra");
const CLAVE_BARRA = "barra-oculta";

// La preferencia se guarda en el navegador de la app. Más adelante pasará a los ajustes de C#.
function leerPreferenciaBarra() {
  try { return localStorage.getItem(CLAVE_BARRA) === "si"; } catch { return false; }
}
function guardarPreferenciaBarra(oculta) {
  try { localStorage.setItem(CLAVE_BARRA, oculta ? "si" : "no"); } catch { /* sin almacenamiento: no pasa nada */ }
}

function ponerBarra(oculta) {
  if (oculta) app.dataset.barra = "oculta";
  else delete app.dataset.barra;
  barra.inert = oculta; // oculta, no se puede enfocar ni pulsar nada de ella
  const texto = oculta ? "Mostrar barra lateral" : "Ocultar barra lateral";
  botonBarra.setAttribute("aria-expanded", String(!oculta));
  botonBarra.setAttribute("aria-label", texto);
  botonBarra.title = texto + " (Ctrl+Mayús+B)";
}

function alternarBarra() {
  const oculta = !app.dataset.barra;
  ponerBarra(oculta);
  guardarPreferenciaBarra(oculta);
}

botonBarra.addEventListener("click", alternarBarra);
document.addEventListener("keydown", (evento) => {
  if (!(evento.ctrlKey && evento.shiftKey && evento.key.toLowerCase() === "b")) return;
  if (document.querySelector("dialog[open]")) return; // con el editor abierto no se toca la barra
  evento.preventDefault();
  alternarBarra();
});

ponerBarra(leerPreferenciaBarra());
// Las animaciones se activan después del primer pintado, para que al arrancar no se vea cómo se cierra
requestAnimationFrame(() => requestAnimationFrame(() => app.classList.add("listo")));

// ---------- Archivo y papelera ----------
document.querySelectorAll("[data-ver]").forEach((enlace) =>
  enlace.addEventListener("click", () => abrirVista(enlace.dataset.ver))
);
document.addEventListener("vistacambiada", marcarActivo);