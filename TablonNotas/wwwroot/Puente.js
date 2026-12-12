// Puente con C#: mensajes JSON en los dos sentidos (ver Mensajes.cs).
// Formato de todos los mensajes: { tipo: "nota.guardar", datos: { ... } }

// ---------- JavaScript -> C# ----------
export function enviar(tipo, datos = {}) {
  const mensaje = { tipo, datos };
  console.log("→ C#", mensaje); // útil para depurar con F12
  // Dentro de la app existe window.chrome.webview; en un navegador normal no, y solo se ve el log
  if (window.chrome && window.chrome.webview) {
    window.chrome.webview.postMessage(mensaje);
  }
}

// ---------- C# -> JavaScript ----------
const manejadores = new Map(); // tipo -> lista de funciones

// Registra qué hacer cuando llega un mensaje de un tipo (por ejemplo "tablon.cargar").
// Un mismo tipo puede tener varios manejadores: se ejecutan todos, en el orden en que se registraron.
export function alRecibir(tipo, funcion) {
  if (!manejadores.has(tipo)) manejadores.set(tipo, []);
  manejadores.get(tipo).push(funcion);
}

// C# envía el mensaje con PostWebMessageAsJson, así que evento.data ya es un objeto { tipo, datos }
if (window.chrome && window.chrome.webview) {
  window.chrome.webview.addEventListener("message", (evento) => {
    const { tipo, datos } = evento.data;
    console.log("← C#", evento.data);
    const funciones = manejadores.get(tipo);
    if (funciones) funciones.forEach((funcion) => funcion(datos));
    else console.warn("Mensaje de C# sin manejador:", tipo);
  });
}