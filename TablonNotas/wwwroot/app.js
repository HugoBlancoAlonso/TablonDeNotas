// Punto de entrada de la app: carga el tablón, la barra lateral y el editor de notas y se conecta con C#.
import "./registro.js"; // el primero, para atrapar también los errores de los demás
import { cargarTablon, restaurarNota, destacarNota } from "./tablon.js";
import { cerrarVista } from "./vistas.js";
import "./editor/editor.js";
import "./barra.js";
import "./busqueda.js";
import "./tema.js";
import "./ajustes/ajustes.js";
import "./atajos.js";
import "./exportar.js";
import { enviar, alRecibir } from "./puente.js";

console.log("Tablón de notas cargado");

// Primero se dice qué hacer con lo que llegue de C#, y solo después se avisa de que estamos listos
alRecibir("tablon.cargar", cargarTablon);
alRecibir("nota.restaurada", restaurarNota);
// "Nueva nota" desde el menú del icono de la bandeja
alRecibir("nota.nueva", () => {
  cerrarVista();
  document.getElementById("btn-nueva-nota").click();
});
// Al pulsar el aviso de Windows de una nota: se sale de Archivo/Papelera/búsqueda si hacía falta y se señala la nota
alRecibir("nota.destacar", (datos) => {
  cerrarVista();
  setTimeout(() => destacarNota(datos.id), 120);
});
alRecibir("error", (datos) => console.error("Error desde C#:", datos.mensaje));
enviar("app.lista");