// Ventana de ajustes: se abre con el botón "Ajustes" de la barra lateral.
// El marcado está en ajustes.html y los estilos en ajustes.css.
// Los cambios se aplican al momento (no hay botón de aceptar): se ve el resultado mientras se elige.
import { preferenciaTema, ponerTema, preferenciaEstilo, ponerEstilo } from "../tema.js";
import { enviar, alRecibir } from "../puente.js";
import { mostrarAviso } from "../aviso.js";

// El marcado de la ventana se carga una vez y se añade a la página
const respuesta = await fetch(new URL("ajustes.html", import.meta.url));
if (!respuesta.ok) throw new Error("No se pudo cargar ajustes/ajustes.html");
document.body.insertAdjacentHTML("beforeend", await respuesta.text());

const dialogo = document.getElementById("ajustes");

// C# deja los ajustes guardados en window.AJUSTES al cargar la página; por defecto la app sigue en la bandeja
let cerrarABandeja = !(window.AJUSTES && window.AJUSTES.cerrarABandeja === false);

// Marca en la ventana lo que está elegido ahora mismo
function marcarElegido() {
  dialogo.querySelector('input[name="tema"][value="' + preferenciaTema() + '"]').checked = true;
  dialogo.querySelector('input[name="estilo"][value="' + preferenciaEstilo() + '"]').checked = true;
  dialogo.querySelector('input[name="cerrar-bandeja"]').checked = cerrarABandeja;
}

document.getElementById("btn-ajustes").addEventListener("click", () => {
  marcarElegido();
  dialogo.showModal();
});

document.getElementById("ajustes-cerrar").addEventListener("click", () => dialogo.close());

// Clic fuera de la ventana (en la zona oscurecida): se cierra
dialogo.addEventListener("click", (evento) => {
  if (evento.target === dialogo) dialogo.close();
});

dialogo.addEventListener("change", (evento) => {
  const { name, value } = evento.target;
  if (name === "cerrar-bandeja") {
    cerrarABandeja = evento.target.checked;
    enviar("ajustes.guardar", { cerrarABandeja });
    return;
  }
  if (name === "tema") ponerTema(value);
  if (name === "estilo") ponerEstilo(value);
});

// ---------- Copia de seguridad ----------
// C# abre los cuadros de "Guardar como" y "Abrir" de Windows y hace el trabajo; aquí solo se pide y se muestra el resultado
document.getElementById("copia-exportar").addEventListener("click", () => enviar("copia.exportar"));
document.getElementById("copia-importar").addEventListener("click", () => enviar("copia.importar"));
// La ventana de ajustes tapa los avisos de la página, así que el resultado se escribe dentro de ella
const estadoCopia = document.getElementById("copia-estado");
alRecibir("copia.resultado", (datos) => {
  estadoCopia.textContent = datos.mensaje;
  estadoCopia.dataset.error = datos.ok ? "" : "true";
  if (!dialogo.open) mostrarAviso(datos.mensaje, null, datos.ok ? 4000 : 8000);
});
dialogo.addEventListener("close", () => { estadoCopia.textContent = ""; });