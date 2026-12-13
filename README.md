# GameStation · Catálogo de videojuegos (WPF)

Proyecto de **Desarrollo de Interfaces** — Fernando Torre-Enciso Pérez.

Launcher de videojuegos en WPF (.NET 10) con login contra MySQL (Práctica 3) y, desde la **Práctica 4**:

- **Interfaz natural por voz** (UD2) con `System.Speech`: órdenes habladas en español y respuesta hablada.
- **Componente `TarjetaJuego`** (UD3) en una biblioteca de controles propia: `Catalogo.Componentes`.
- **Catálogo y carrito**: la Home carga los juegos de la tabla `Juegos` y crea una `TarjetaJuego` por juego; ventana **Carrito** con quitar y vaciar.

## Requisitos

- Windows 10/11 con Visual Studio (carga de trabajo «Desarrollo de escritorio de .NET») y el SDK de .NET 10.
- MySQL Server 8 en `localhost:3306`.
- Para la voz: un micrófono y el reconocedor de voz de Windows en español
  (*Configuración › Hora e idioma › Idioma y región › Español (España) › Opciones › Reconocimiento de voz*).
  Si no está, la aplicación usa el reconocedor que haya instalado y lo indica.

## Puesta en marcha

1. Ejecutar `WpfApp1/database.sql` como root (MySQL Workbench o `mysql -u root -p < database.sql`).
   Crea la base de datos `catalogo_videojuegos`, las tablas `Usuarios` y `Juegos` (8 juegos de prueba)
   y el usuario de conexión `catalogo_app` con permisos mínimos.
2. Abrir `WpfApp1.slnx` en Visual Studio, compilar (se restauran `MySql.Data` y `System.Speech` desde NuGet) y ejecutar `WpfApp1`.
3. Iniciar sesión, por ejemplo con `admin` / `1234`.

## Estructura

```
WpfApp1.slnx
├── Catalogo.Componentes/          Biblioteca de controles (aparece en el Cuadro de herramientas)
│   ├── TarjetaJuego.xaml(.cs)     Componente: propiedades con valores por defecto, Category/Description,
│   │                              eventos AgregadoAlCarrito y VerDetalle
│   └── CarritoEventArgs.cs        Datos del evento AgregadoAlCarrito
├── WpfApp1/
│   ├── database.sql               Script de la base de datos (Usuarios + Juegos)
│   ├── Caratulas/                 Carátulas de los juegos (se copian junto al .exe)
│   ├── Datos/                     JuegoCatalogo, JuegoRepositorio (SELECT de Juegos), Caratulas
│   ├── InterfazNatural/           ControlPorVoz (reconocimiento + síntesis) y OrdenVoz
│   ├── Modelos/Carrito.cs         Carrito y líneas del carrito
│   ├── Vistas/InicioVista         Home: catálogo con una TarjetaJuego por juego (WrapPanel)
│   ├── CarritoWindow              Ventana Carrito: lista, total, quitar y vaciar
│   └── MainWindow                 Botón de carrito (contador + total), micrófono y respuesta de la voz
└── Pruebas/TC05_alta_juego.sql    INSERT para el caso de prueba TC 05
```

> En WPF el equivalente del `FlowLayoutPanel` de Windows Forms es el `WrapPanel`: las tarjetas se colocan
> en filas y bajan a la siguiente cuando no caben.

## Componente `TarjetaJuego`

| Propiedad | Tipo | Por defecto | Descripción |
|---|---|---|---|
| `JuegoId` | `int` | `0` | id del juego en la tabla `Juegos` |
| `Titulo` | `string` | `"Título del juego"` | título |
| `Plataforma` | `string` | `"PC"` | plataforma |
| `Precio` | `decimal` | `0` (muestra «Gratis») | precio en euros; los negativos se corrigen a 0 |
| `Caratula` | `ImageSource` | `null` (carátula genérica) | imagen de la carátula |
| `EnCarrito` | `bool` | `false` | el botón pasa a «En el carrito» y se desactiva |
| `Seleccionada` | `bool` | `false` | resalta la tarjeta (juego elegido por voz) |
| `TextoBoton` | `string` | `"Añadir al carrito"` | texto del botón |
| `ColorAcento` | `Brush` | `#7C5CFC` | color del botón y del resaltado |
| `PrecioTexto` | `string` (solo lectura) | `"Gratis"` | precio con formato español |

Eventos (enrutados, *bubble*): **`AgregadoAlCarrito`** (`CarritoEventArgs` con `JuegoId`, `Titulo`, `Plataforma`, `Precio`, `Caratula`) y **`VerDetalle`** (clic en la carátula).
Método público `AgregarAlCarrito()`: lanza el mismo evento que el botón (lo usa la voz).

## Órdenes de voz

El micrófono de la barra superior indica el estado (verde = escuchando). Se activa y desactiva con un clic o con **Ctrl + M**.

| Orden | Acción |
|---|---|
| «buscar *título*» | filtra el catálogo y selecciona el juego |
| «siguiente» / «anterior» / «juego *tres*» | cambia el juego seleccionado |
| «añadir al carrito» · «añadir *título* al carrito» | añade el juego (lanza `AgregadoAlCarrito`) |
| «ver detalle» | ficha del juego seleccionado |
| «ver carrito» / «cerrar carrito» | abre / cierra la ventana Carrito |
| «quitar del carrito» · «quitar *título*» | quita el juego del carrito |
| «vaciar carrito» | vacía el carrito |
| «total» | dice cuántos juegos hay y el total |
| «mostrar todos» | quita la búsqueda |
| «ayuda» | lista de órdenes |
| «desactivar voz» | deja de escuchar |

Cada orden reconocida se indica en pantalla («Orden reconocida · 92 %» y la frase) y se responde hablando.
Si lo que se dice no es una orden, aparece **«Interacción no reconocida»** y no se hace nada.
