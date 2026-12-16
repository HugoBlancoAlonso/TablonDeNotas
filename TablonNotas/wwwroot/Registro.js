// Los errores de JavaScript no deben perderse en una consola que el usuario no ve:
// se mandan a C#, que los apunta en el archivo de registro (%LocalAppData%\TablonNotas\logs).
import { enviar } from "./puente.js";

let enviados = 0;
const MAXIMO = 20; // por si un error se repite sin parar, que no llene el archivo

function apuntar(nivel, mensaje) {
  if (enviados >= MAXIMO) return;
  enviados++;
  enviar("registro.js", { nivel, mensaje: String(mensaje).slice(0, 2000) });
}

window.addEventListener("error", (evento) => {
  const donde = evento.filename ? ` (${evento.filename.split("/").pop()}:${evento.lineno})` : "";
  apuntar("error", (evento.message || "error") + donde);
});

window.addEventListener("unhandledrejection", (evento) => {
  const motivo = evento.reason && evento.reason.stack ? evento.reason.stack : evento.reason;
  apuntar("error", "Promesa rechazada: " + motivo);
});