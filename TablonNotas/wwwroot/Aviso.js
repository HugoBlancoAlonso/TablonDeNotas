// Avisos breves en la parte de abajo de la pantalla. Pueden llevar un botón, por ejemplo "Deshacer".
let temporizador = null;

// accion (opcional): { etiqueta: "Deshacer", hacer: () => ... }
export function mostrarAviso(texto, accion = null, milisegundos = 4000) {
  clearTimeout(temporizador);
  document.querySelectorAll(".aviso").forEach((aviso) => aviso.remove());

  const aviso = document.createElement("div");
  aviso.className = "aviso";
  aviso.setAttribute("role", "status");

  const mensaje = document.createElement("span");
  mensaje.textContent = texto;
  aviso.append(mensaje);

  if (accion) {
    const boton = document.createElement("button");
    boton.type = "button";
    boton.className = "aviso-accion";
    boton.textContent = accion.etiqueta;
    boton.addEventListener("click", () => {
      aviso.remove();
      accion.hacer();
    });
    aviso.append(boton);
  }

  document.body.appendChild(aviso);
  temporizador = setTimeout(() => aviso.remove(), milisegundos);
}