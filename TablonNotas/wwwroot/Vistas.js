// Todos los tablones, archivo y papelera: listas que sustituyen al tablón mientras están abiertas.
// Mientras una de ellas está abierta, el tablón se oculta (app.dataset.modo).
import { enviar, alRecibir } from "./puente.js";
import { mostrarAviso } from "./aviso.js";
import { etiquetaFecha, destacarNota } from "./tablon.js";

const app = document.querySelector(".app");
const titulo = document.querySelector(".titulo");
const meta = document.querySelector(".meta");
const barra = document.getElementById("vista-lista-barra");
const cuerpo = document.getElementById("vista-lista-cuerpo");

const DIAS_EN_PAPELERA = 30; // el mismo valor que DiasEnPapelera en MainWindow.xaml.cs
const NOMBRES = { tablones: "Todos los tablones", archivo: "Archivo", papelera: "Papelera" };

let actual = "";           // "" (se ve un tablón), "archivo", "papelera" o "busqueda"
let consultaActual = "";   // lo que se está buscando, si actual es "busqueda"
let tituloGuardado = "";   // título y contador del tablón, para devolverlos al salir
let metaGuardada = "";
let notaPendiente = "";    // nota que hay que destacar cuando se abra su tablón

export function vistaActual() {
  return actual;
}

// Avisa a la barra lateral para que marque el enlace correcto
function avisarCambio() {
  document.dispatchEvent(new CustomEvent("vistacambiada"));
}

// Entra en una pantalla especial, o pasa de una a otra
function entrar(nombre, textoTitulo) {
  if (!actual) {
    tituloGuardado = titulo.textContent;
    metaGuardada = meta.textContent;
  }
  const cambia = actual !== nombre;
  actual = nombre;
  app.dataset.modo = nombre;
  titulo.textContent = textoTitulo;
  if (cambia) {
    barra.replaceChildren();
    cuerpo.replaceChildren();
  }
  avisarCambio();
}

export function abrirVista(nombre) {
  entrar(nombre, NOMBRES[nombre]);
  meta.textContent = "Cargando…";
  barra.replaceChildren();
  cuerpo.replaceChildren();
  enviar("lista.pedir", { vista: nombre });
}

export function abrirBusqueda(consulta) {
  consultaActual = consulta;
  entrar("busqueda", "Resultados");
  meta.textContent = "Buscando…"; // los resultados anteriores se quedan hasta que lleguen los nuevos
  enviar("notas.buscar", { consulta });
}

export function cerrarVista() {
  if (!actual) return;
  actual = "";
  consultaActual = "";
  delete app.dataset.modo;
  titulo.textContent = tituloGuardado;
  meta.textContent = metaGuardada;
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

// Un tablón que está en la papelera: se recupera entero, con todas sus notas
function crearTarjetaTablonEliminado(t) {
  const tarjeta = document.createElement("article");
  tarjeta.className = "tarjeta-nota nota--gris";
  tarjeta.dataset.id = t.id;

  const info = document.createElement("div");
  info.className = "tarjeta-info";
  const nombre = document.createElement("h2");
  nombre.className = "tarjeta-titulo";
  nombre.textContent = "Tablón: " + t.nombre;
  const extracto = document.createElement("p");
  extracto.className = "tarjeta-extracto";
  extracto.textContent = t.notas === 0 ? "Sin notas" : t.notas === 1 ? "Con 1 nota" : "Con " + t.notas + " notas";
  const pie = document.createElement("p");
  pie.className = "tarjeta-meta";
  const restantes = Math.max(0, DIAS_EN_PAPELERA - diasDesde(t.eliminado));
  pie.textContent =
    restantes === 0 ? "Se eliminará hoy" : restantes === 1 ? "Se eliminará mañana" : "Se eliminará en " + restantes + " días";
  info.append(nombre, extracto, pie);

  const acciones = document.createElement("div");
  acciones.className = "tarjeta-acciones";
  const borrar = boton("Eliminar para siempre", () =>
    confirmar(borrar, () => enviar("tablon.eliminarDefinitivo", { id: t.id }))
  );
  borrar.classList.add("peligro");
  acciones.append(
    boton("Restaurar", () => {
      enviar("tablon.restaurar", { id: t.id });
      mostrarAviso("Tablón «" + t.nombre + "» restaurado");
    }),
    borrar
  );

  tarjeta.append(info, acciones);
  return tarjeta;
}

function textoCantidad(n, uno, varios) {
  return n === 1 ? "1 " + uno : n + " " + varios;
}

function pintar(vista, notas, tablones = []) {
  const partes = [];
  if (tablones.length > 0) partes.push(textoCantidad(tablones.length, "tablón", "tablones"));
  if (notas.length > 0 || tablones.length === 0) partes.push(textoCantidad(notas.length, "nota", "notas"));
  meta.textContent = partes.join(" · ");

  const texto = document.createElement("p");
  texto.textContent =
    vista === "papelera"
      ? "Las notas y los tablones se eliminan para siempre a los " + DIAS_EN_PAPELERA + " días."
      : "Las notas archivadas no salen en su tablón, pero se conservan.";
  barra.replaceChildren(texto);

  if (vista === "papelera" && (notas.length > 0 || tablones.length > 0)) {
    const vaciar = boton("Vaciar papelera", () => confirmar(vaciar, () => enviar("papelera.vaciar")));
    vaciar.classList.add("peligro");
    barra.append(vaciar);
  }

  if (notas.length === 0 && tablones.length === 0) {
    const vacio = document.createElement("p");
    vacio.className = "vista-lista-vacia";
    vacio.textContent =
      vista === "papelera"
        ? "La papelera está vacía."
        : "No hay notas archivadas. Puedes archivar una desde su ventana de edición.";
    cuerpo.replaceChildren(vacio);
    return;
  }
  cuerpo.replaceChildren(
    ...tablones.map(crearTarjetaTablonEliminado), // primero los tablones
    ...notas.map((item) => crearTarjeta(item, vista))
  );
}

// ---------- Mensajes de C# ----------
alRecibir("lista.notas", (datos) => {
  if (datos.vista !== actual) return; // ha llegado tarde: ya se ha cambiado de pantalla
  pintar(datos.vista, datos.notas, datos.tablones ?? []);
});

// ---------- Resultados de la búsqueda ----------
// Letras en minúscula y sin tildes, una por cada letra del texto: así las posiciones coinciden con el original
function sinTildes(texto) {
  return texto
    .split("")
    .map((c) => {
      const codigo = c.charCodeAt(0);
      if (codigo >= 0xd800 && codigo <= 0xdfff) return c; // mitades de emojis: se dejan igual
      return c.normalize("NFD")[0].toLowerCase()[0];
    })
    .join("");
}

// Escribe el texto en el elemento, marcando todas las veces que aparece lo buscado
function resaltar(elemento, texto, consulta) {
  const buscada = sinTildes(consulta);
  const normal = sinTildes(texto);
  const partes = [];
  let desde = 0;
  let i;
  while (buscada && (i = normal.indexOf(buscada, desde)) >= 0) {
    if (i > desde) partes.push(texto.slice(desde, i));
    const marca = document.createElement("mark");
    marca.textContent = texto.slice(i, i + buscada.length);
    partes.push(marca);
    desde = i + buscada.length;
  }
  if (desde < texto.length) partes.push(texto.slice(desde));
  elemento.replaceChildren(...partes);
}

function crearTarjetaBusqueda(resultado, consulta) {
  const nota = resultado.nota;
  const tarjeta = document.createElement("article");
  tarjeta.className = "tarjeta-nota nota--" + nota.color;
  tarjeta.dataset.id = nota.id;

  const info = document.createElement("div");
  info.className = "tarjeta-info";
  const nombre = document.createElement("h2");
  nombre.className = "tarjeta-titulo";
  resaltar(nombre, nota.titulo || "Sin título", consulta);
  const extracto = document.createElement("p");
  extracto.className = "tarjeta-extracto";
  resaltar(extracto, resultado.extracto, consulta);
  const pie = document.createElement("p");
  pie.className = "tarjeta-meta";
  pie.textContent = "Tablón " + resultado.tablonNombre;
  info.append(nombre, extracto, pie);

  const acciones = document.createElement("div");
  acciones.className = "tarjeta-acciones";
  acciones.append(
    boton("Ver en el tablón", () => {
      notaPendiente = nota.id;
      enviar("tablon.abrir", { id: nota.tablonId });
    })
  );

  tarjeta.append(info, acciones);
  return tarjeta;
}

function pintarBusqueda(consulta, resultados) {
  const cantidad = resultados.length === 1 ? "1 resultado" : resultados.length + " resultados";
  meta.textContent = cantidad + " para «" + consulta + "»";

  const texto = document.createElement("p");
  texto.textContent = "Se busca en el título y en el texto de las notas de todos los tablones.";
  barra.replaceChildren(texto);

  if (resultados.length === 0) {
    const vacio = document.createElement("p");
    vacio.className = "vista-lista-vacia";
    vacio.textContent = "Ninguna nota contiene «" + consulta + "».";
    cuerpo.replaceChildren(vacio);
    return;
  }
  cuerpo.replaceChildren(...resultados.map((r) => crearTarjetaBusqueda(r, consulta)));
}

alRecibir("notas.resultados", (datos) => {
  // Si ya se ha escrito otra cosa o se ha cambiado de pantalla, esta respuesta llega tarde
  if (actual !== "busqueda" || datos.consulta !== consultaActual) return;
  pintarBusqueda(datos.consulta, datos.resultados);
});

// Al abrirse el tablón de la nota elegida, se desplaza hasta ella y se destaca un momento
alRecibir("tablon.cargar", () => {
  if (!notaPendiente) return;
  const id = notaPendiente;
  notaPendiente = "";
  setTimeout(() => destacarNota(id), 80); // cuando el tablón ya se ha dibujado y se ve
});

// ---------- Todos los tablones ----------
function fechaCorta(iso) {
  return iso ? new Date(iso).toLocaleDateString("es-ES", { day: "numeric", month: "short", year: "numeric" }) : "—";
}

// Cada tablón se queda con un color según su posición en la lista
const COLORES_TABLON = ["amarilla", "azul", "verde", "coral", "lila", "naranja", "turquesa", "rosa", "celeste", "lima"];

function crearTarjetaTablon(t, indice) {
  const tarjeta = document.createElement("article");
  tarjeta.className = "tarjeta-tablon nota--" + COLORES_TABLON[indice % COLORES_TABLON.length];
  tarjeta.dataset.id = t.id;
  tarjeta.tabIndex = 0;
  tarjeta.addEventListener("click", () => enviar("tablon.abrir", { id: t.id }));
  tarjeta.addEventListener("keydown", (e) => {
    if (e.key === "Enter" || e.key === " ") {
      e.preventDefault();
      enviar("tablon.abrir", { id: t.id });
    }
  });

  const info = document.createElement("div");
  info.className = "tarjeta-info";
  const nombre = document.createElement("h2");
  nombre.className = "tarjeta-titulo";
  nombre.textContent = t.nombre;
  const pie = document.createElement("p");
  pie.className = "tarjeta-meta";
  pie.textContent = t.notas === 0 ? "Sin notas" : t.notas === 1 ? "1 nota" : t.notas + " notas";
  const fechas = document.createElement("p");
  fechas.className = "tarjeta-fechas";
  fechas.append(
    "Creado: " + fechaCorta(t.creado),
    document.createElement("br"),
    "Modificado: " + fechaCorta(t.modificado)
  );
  info.append(nombre, pie, fechas);

  tarjeta.append(info);
  return tarjeta;
}

function pintarTablones(tablones) {
  const total = tablones.reduce((suma, t) => suma + t.notas, 0);
  meta.textContent =
    (tablones.length === 1 ? "1 tablón" : tablones.length + " tablones") +
    " · " + (total === 1 ? "1 nota" : total + " notas");
  const texto = document.createElement("p");
  texto.textContent = "Pulsa un tablón para abrirlo.";
  barra.replaceChildren(texto);
  if (tablones.length === 0) {
    const vacio = document.createElement("p");
    vacio.className = "vista-lista-vacia";
    vacio.textContent = "Todavía no hay tablones. Crea uno desde la barra lateral.";
    cuerpo.replaceChildren(vacio);
    return;
  }
  const rejilla = document.createElement("div");
  rejilla.className = "rejilla-tablones";
  rejilla.append(...tablones.map(crearTarjetaTablon));
  cuerpo.replaceChildren(rejilla);
}

// La lista llega al abrir la pantalla y cada vez que cambia algo (crear, renombrar, borrar, notas nuevas)
alRecibir("tablones.lista", (datos) => {
  if (actual === "tablones") pintarTablones(datos.tablones);
});