// Ventana de ajustes: se abre con el botón "Ajustes" de la barra lateral.
// El marcado está en ajustes.html y los estilos en ajustes.css.
// Los cambios se aplican al momento (no hay botón de aceptar): se ve el resultado mientras se elige.
import { preferenciaTema, ponerTema, preferenciaEstilo, ponerEstilo } from "../tema.js";

// El marcado de la ventana se carga una vez y se añade a la página
const respuesta = await fetch(new URL("ajustes.html", import.meta.url));
if (!respuesta.ok) throw new Error("No se pudo cargar ajustes/ajustes.html");
document.body.insertAdjacentHTML("beforeend", await respuesta.text());

const dialogo = document.getElementById("ajustes");

// Marca en la ventana lo que está elegido ahora mismo
function marcarElegido() {
  dialogo.querySelector('input[name="tema"][value="' + preferenciaTema() + '"]').checked = true;
  dialogo.querySelector('input[name="estilo"][value="' + preferenciaEstilo() + '"]').checked = true;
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
  if (name === "tema") ponerTema(value);
  if (name === "estilo") ponerEstilo(value);
});