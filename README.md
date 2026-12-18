<div align="center">

# 🗒️ Tablón de notas

**Tus ideas, pegadas donde quieras.**
Una aplicación de escritorio para Windows con tablones de notas tipo folio sobre una cuadrícula.

![Estado](https://img.shields.io/badge/estado-en%20desarrollo-f6d84c?style=for-the-badge&labelColor=3b3100)
![Plataforma](https://img.shields.io/badge/Windows-10%20%7C%2011-2750d8?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-10%20LTS-512bd4?style=for-the-badge)
![Versión](https://img.shields.io/badge/versi%C3%B3n-1.0%20en%20camino-18212d?style=for-the-badge)

[Características](#-qué-puedes-hacer) · [Descarga](#-descarga) · [Atajos](#-atajos-de-teclado) · [Para desarrolladores](#-para-desarrolladores) · [Próxima versión](#-próxima-versión-v2)

</div>

> 🚧 **La aplicación está en desarrollo y todavía no se puede descargar.**
> Estará disponible próximamente. Cuando termine el desarrollo, aquí se explicará cómo instalarla.

<!--
  Cuando haya capturas, añadirlas aquí. Ideas: tablón claro, tablón oscuro, nota abierta, ajustes.
  ![Tablón en modo claro](docs/tablon-claro.png)
-->

---

## ✨ Qué puedes hacer

Tablón de notas te deja organizar lo que tienes en la cabeza como si usaras notas de papel sobre un corcho, pero con la comodidad de una app de escritorio. Todo se guarda en tu propio ordenador.

### 📌 Notas sobre una cuadrícula
- **Crea una nota** con doble clic en una celda libre, con el botón «Nueva nota» o con `Ctrl` + `N`.
- **Muévela** haciendo clic y arrastrando desde el centro. Se coloca sola en la cuadrícula.
- **Cambia su tamaño** arrastrando desde el borde. Crece o se encoge por celdas.
- **Las notas no se mueven de sitio** si haces la ventana más estrecha o más baja. Cada una se queda en su celda y el tablón se desplaza.
- **Elige entre 12 colores** para cada nota.

### ✍️ Un editor cómodo
- Un solo clic sobre una nota abre su editor en una ventana grande, con el color de la nota.
- La barra de formato está abajo, junto a los botones: tamaño y fuente del texto, negrita, cursiva, subrayado, listas y **casillas de verificación**.
- Tres botones claros: **Aceptar** guarda, **Cancelar** descarta y **Eliminar** (en rojo) manda la nota a la papelera.
- Las casillas de una lista de tareas se pueden marcar **directamente desde el tablón**, sin abrir la nota.

### 🗂️ Varios tablones
- Crea, renombra y borra tablones desde la barra lateral.
- **Todos los tablones** muestra cada tablón como un cuadrado de color, con su número de notas y las fechas de creación y última modificación.
- La barra lateral se puede ocultar con `Ctrl` + `Mayús` + `B`.
- La app recuerda el último tablón que tenías abierto.

### 🔎 Buscar, archivar y recuperar
- **Búsqueda** en el título y en el texto de las notas de todos los tablones (`Ctrl` + `K`). Los resultados resaltan lo que buscabas y te llevan a la nota.
- **Archivo**: guarda notas que ya no quieres ver en el tablón, pero que no quieres perder.
- **Papelera**: las notas borradas se pueden restaurar durante 30 días. Después se eliminan para siempre.

### ⏰ Recordatorios
- Pon una fecha y hora a una nota y Windows te avisa con una notificación.
- Al pulsar la notificación se abre la nota.
- Las notas con recordatorio muestran una campana en el tablón.

### 🪟 Hecha para Windows
- **Icono en la bandeja del sistema** con menú: abrir, nueva nota y salir. Al cerrar la ventana, la app puede seguir en la bandeja para que los recordatorios lleguen.
- **La ventana recuerda** su tamaño y su posición.
- **Modo claro y oscuro**, y dos estilos: el clásico y el moderno.
- **Copias de seguridad** en un archivo JSON, con exportar e importar. Al importar se combinan las notas, sin borrar nada de lo que ya tienes.
- **Exportar un tablón** como imagen (PNG) o como PDF.

---

## ⌨️ Atajos de teclado

| Atajo | Qué hace |
|---|---|
| `Ctrl` + `N` | Nueva nota |
| `Ctrl` + `K` | Buscar en las notas |
| `Ctrl` + `Mayús` + `B` | Mostrar u ocultar la barra lateral |
| `Ctrl` + `Mayús` + `D` | Cambiar entre claro y oscuro |
| `Ctrl` + `,` | Abrir los ajustes |
| `Ctrl` + `Intro` | Aceptar los cambios de una nota |
| `Ctrl` + `B` / `I` / `U` | Negrita, cursiva y subrayado en el editor |
| `Esc` | Cancelar o cerrar la ventana abierta |

Las notas también se pueden abrir con el teclado: muévete con `Tab` y pulsa `Intro` o `Espacio`.

---

## ⚙️ Ajustes

Se abren con `Ctrl` + `,` o con el botón de la barra lateral.

- **Tema:** claro u oscuro.
- **Estilo:** clásico o moderno.
- **Cerrar a la bandeja:** al cerrar la ventana, la app sigue abierta junto al reloj.
- **Copias de seguridad:** exportar e importar tus notas.
- **Chuleta de atajos** a mano.

Tus ajustes se guardan solos y se conservan al cerrar la app.

---

## 📥 Descarga

> 🚧 **Próximamente.**
> Tablón de notas está en desarrollo y todavía no tiene instalador.
> Cuando esté listo, esta sección explicará cómo descargarlo e instalarlo en Windows 10 y 11.

<!-- Rellenar al terminar la fase 10 de la ruta de desarrollo: enlace a GitHub Releases, tipo de instalador y requisitos. -->

---

## 🔒 Tus datos

- Todo se guarda **en tu ordenador**, en `%LocalAppData%\TablonNotas`.
- La app no necesita internet para funcionar.
- No hay cuentas ni servidores.
- Tus notas están en una base de datos SQLite (`tablon.db`). Puedes hacer una copia cuando quieras desde Ajustes.

---

## 🛠️ Para desarrolladores

### Tecnología

| Parte | Tecnología |
|---|---|
| Aplicación | C# · .NET 10 (LTS) · WPF |
| Interfaz | HTML, CSS y JavaScript (módulos ES) dentro de **WebView2** |
| Base de datos | SQLite con Entity Framework Core 10 |
| Servicios | Inyección de dependencias (`Microsoft.Extensions.DependencyInjection`) |
| Registro de errores | Serilog con archivos diarios |
| Entorno | Visual Studio Community |

La parte visual está hecha en web y la parte de datos, en C#. Así la interfaz se puede probar en un navegador normal y cambiarse sin tocar la base de datos.

### Cómo funciona

```
┌──────────────────────────── Ventana WPF (MainWindow) ────────────────────────────┐
│                                                                                    │
│   ┌──────────── WebView2 ────────────┐        ┌────────── C# ──────────┐          │
│   │  wwwroot/  (HTML, CSS, JS)       │ ─────► │  Servicios             │          │
│   │  tablón, editor, barra, ajustes  │ mensajes│  Notas · Tablones      │          │
│   │                                  │ ◄───── │  Ajustes · Copias      │          │
│   └──────────────────────────────────┘  JSON  │  Recordatorios · Aviso │          │
│                                                └───────────┬────────────┘          │
│                                                            ▼                       │
│                                                   SQLite  (tablon.db)              │
└────────────────────────────────────────────────────────────────────────────────────┘
```

- La página se sirve desde la carpeta `wwwroot` mediante un host virtual (`https://app.local/index.html`), así no depende de internet.
- **Puente JavaScript ↔ C#:** se comunican con mensajes JSON con la forma `{ "tipo": "nota.guardar", "datos": { ... } }`.
  - De JavaScript a C#: `chrome.webview.postMessage`, con `enviar(tipo, datos)` en `puente.js`.
  - De C# a JavaScript: `PostWebMessageAsJson`, recibidos con `alRecibir(tipo, función)`.
  - Los tipos y los datos están definidos en `Mensajes.cs`.
- **Cuadrícula:** el tablón usa CSS Grid con celdas de tamaño fijo, así que las notas ocupan celdas y no se recolocan al cambiar el tamaño de la ventana.
- **Recordatorios:** un temporizador revisa cada 30 segundos las notas con aviso pendiente y lanza una notificación de Windows con `NotifyIcon`.
- **Exportar a imagen o PDF:** se usa el protocolo de depuración de WebView2 (`Page.captureScreenshot`) y `PrintToPdfAsync`.

### Estructura del proyecto

```
TablonNotas/
├── App.xaml.cs                  Arranque, servicios y registro de errores
├── MainWindow.xaml(.cs)         Ventana, puente de mensajes y bandeja
├── MainWindow.Exportar.cs       Exportar a imagen y PDF
├── Mensajes.cs                  Mensajes JSON entre JavaScript y C#
├── Datos/                       Modelos (Tablon, Nota, EstadoNota) y TablonContexto
├── Migrations/                  Migraciones de EF Core
├── Servicios/                   Notas, tablones, ajustes, copias, recordatorios, avisos
└── wwwroot/
    ├── index.html, style.css    Página principal y estilos (temas con variables CSS)
    ├── app.js, puente.js        Arranque y comunicación con C#
    ├── tablon.js, barra.js      Tablón, notas y barra lateral
    ├── vistas.js, busqueda.js   Todos los tablones, archivo, papelera y búsqueda
    ├── editor/                  Editor de notas (HTML, CSS y JS propios)
    └── ajustes/                 Diálogo de ajustes
```

### Dónde se guardan los datos

| Qué | Dónde |
|---|---|
| Base de datos | `%LocalAppData%\TablonNotas\tablon.db` |
| Ajustes | `%LocalAppData%\TablonNotas\ajustes.json` |
| Registros | `%LocalAppData%\TablonNotas\logs\tablon-AAAAMMDD.log` (se guardan 14 días) |

La base de datos se actualiza sola al arrancar (`MigrateAsync`).

### Compilar y ejecutar

Necesitas:
- Windows 10 u 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio con la carga de trabajo **Desarrollo de escritorio con .NET**
- [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) (ya viene con Windows 11 y con Microsoft Edge)

```bash
git clone https://github.com/HugoBlancoAlonso/TablonDeNotas.git
cd TablonDeNotas
dotnet build
dotnet run --project TablonNotas
```

O abre `TablonNotas.slnx` en Visual Studio y pulsa **F5**.

Los archivos de `wwwroot` se copian a la carpeta de salida al compilar. Si añades archivos nuevos y no se ven, haz **Recompilar solución**.

### Migraciones de la base de datos

```powershell
# Desde la Consola del Administrador de paquetes de Visual Studio
Add-Migration NombreDeLaMigracion
Update-Database
```

Los paquetes de Entity Framework Core deben estar todos en la misma versión (10.0.x).

### Depurar

- Pulsa **F12** con la ventana abierta para ver las herramientas de desarrollo del navegador. Todos los mensajes entre JavaScript y C# se escriben en la consola.
- Los errores de JavaScript también se mandan a C# y quedan en el archivo de registro.

---

## 🗺️ Estado del proyecto

- [x] Ventana WPF con WebView2
- [x] Tablón con cuadrícula, notas que se mueven y cambian de tamaño
- [x] Editor de notas con formato y casillas
- [x] Puente de mensajes entre JavaScript y C#
- [x] Base de datos SQLite y servicios
- [x] Varios tablones, barra lateral, búsqueda, archivo y papelera
- [x] Modo oscuro, estilo moderno y ajustes
- [x] Recordatorios, bandeja del sistema, copias de seguridad y exportar a imagen o PDF
- [ ] Pruebas y control de calidad
- [ ] Instalador y primera versión pública

---

## 🔮 Próxima versión (v2)

La versión 2 ya está planificada y traerá **muchas más cosas**. Estas son solo unas pocas:

- 📚 **Orden de apilado:** enviar notas al frente o al fondo, y que se recuerde el orden.
- 📎 **Anclar notas:** al mover la de abajo, se mueven las de encima.
- 🖼️ **Tipos de nota:** de título, de calendario y de foto, y fotos dentro de las notas.
- 📝 **Mejoras del editor:** copiar y pegar estilos, tabular para hacer listas con sangría.
- ⭐ **Favoritos** y una página de **Recordatorios**.
- 🎨 **Más temas** y una barra lateral que puedes hacer más grande o más pequeña.

Y vendrán muchas más. 😉
