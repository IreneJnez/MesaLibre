# MesaLibre: capturas de pantalla

**MesaLibre** es un catálogo de juegos de mesa con dos clientes que usan la misma API REST (`https://localhost:7177/`):

- una **aplicación de Consola** (`MesaLibre.Console`, .NET 10);
- una **aplicación de escritorio WPF**.

Las dos permiten iniciar sesión, consultar el catálogo (unos 2.000 juegos importados de un dataset de Kaggle/BoardGameGeek), crear, editar y eliminar juegos, importar el CSV y hacer consultas en lenguaje natural a través de un asistente MCP.

Las capturas están en la carpeta [`captura`](captura), que sigue la estructura de las carpetas originales:

```
Capturas/
├── Consola/   1.PNG … 8.PNG
└── WPF/       1.png … 8.png
```

---

## Aplicación de Consola

### 1. Pantalla de inicio de sesión
![Consola: inicio de sesión](Capturas/Consola/1.PNG)

Pantalla inicial **«MESALIBRE · Iniciar sesión»**. Confirma que la API está conectada en `https://localhost:7177/` y muestra tres opciones: *Iniciar sesión*, *Crear una cuenta* o *Salir*.

### 2. Menú principal
![Consola: menú principal](Capturas/Consola/2.PNG)

Menú **«Juegos de mesa»** tras iniciar sesión como `admin` (rol *Admin*). Indica la hora a la que caduca la sesión (23:01). Opciones: buscar juegos, ver el detalle de un juego, añadir, editar o eliminar un juego, ver categorías y mecánicas, importar el dataset de Kaggle (CSV), cerrar sesión, consultas en lenguaje natural (MCP) y salir.

### 3. Resultados de una búsqueda
![Consola: resultados de búsqueda](Capturas/Consola/3.PNG)

Tabla de **resultados** con dos juegos (*Root* y *Ascension: Storm of Souls*). Muestra Id, nombre, año, jugadores, duración mínima, nota y ranking. Tiene paginación («Página 1 de 1 · 2 juegos») y estas acciones: `[S]` siguiente, `[A]` anterior, `[Id]` ver detalle y `[Enter]` volver al menú.

### 4. Detalle de un juego
![Consola: detalle de Root](Capturas/Consola/4.PNG)

Al escribir el Id `18031` se abre la **ficha de *Root* (2018)**: descripción, jugadores (2–4), duración (60–90 min), edad mínima (14+), complejidad (3,83/5), valoración (8,07 con 59.387 votos), ranking BGG (30), precio en Amazon, categorías, mecánicas, diseñador (Cole Wehrle) y enlace a BoardGameGeek.

### 5. Editar un juego: formulario
![Consola: edición de un juego](Capturas/Consola/5.PNG)

Opción **«Editar un juego»** con el Id `18031`. Cada campo muestra su valor actual entre corchetes y el rango permitido. Se pulsa Enter para dejar un dato como está o `-` para borrarlo. En el ejemplo se cambian el año (2017), los jugadores (1–8), la duración (120–160 min), la edad mínima (12) y la complejidad (4).

### 6. Editar un juego: resultado
![Consola: juego actualizado](Capturas/Consola/6.PNG)

Continuación de la edición anterior: se vacían categorías, mecánicas y diseñadores con `-`. Aparece el mensaje **«Juego actualizado.»** y la ficha nueva de *Root (2017)* con los cambios: 1–8 jugadores, 120–160 min, 12+, complejidad 4,00 y sin categorías, mecánicas ni diseñadores.

### 7. Importar el dataset de Kaggle
![Consola: importación del CSV](Capturas/Consola/7.PNG)

Opción **«Importar el dataset de Kaggle»**. Primero avisa de que se sustituirán **todos** los juegos y se perderán los cambios hechos a mano, y pide confirmación (`s`). Después muestra el resumen de la importación en MySQL: 2.000 juegos, 85 categorías, 190 mecánicas, 1.339 diseñadores, 0 filas saltadas y 129 ms de lectura del CSV.

### 8. Consultas en lenguaje natural (MCP)
![Consola: asistente en lenguaje natural](Capturas/Consola/8.PNG)

Conversación con el **asistente**. Cada respuesta indica qué herramienta la resolvió:
- «dime un juego al azar» → `[sin tool]`: no la entiende y sugiere ejemplos de preguntas.
- «juegos para 4 jugadores de menos de 60 minutos» → `[Llm → juegos_para_jugadores_y_duracion (jugadores=4, minutosMaximo=60)]`: devuelve una lista con ranking, año, jugadores, duración, edad, nota y precio.
- «dime las categorias» → `[Reglas → listar_categorias]`: devuelve la lista completa de categorías.

---

## Aplicación WPF

### 1. Ventana de inicio de sesión
![WPF: inicio de sesión](Capturas/WPF/1.png)

Ventana de **login** de *MesaLibre, tu catálogo de juegos de mesa*, con los campos Usuario y Contraseña. Tiene un panel desplegable **Servidor** para cambiar la URL de la API (`https://localhost:7177`). Abajo indica que está esperando a que arranque la API (intento 1); mientras tanto, el botón *Entrar* está desactivado.

### 2. Listado de juegos
![WPF: listado de juegos](Capturas/WPF/2.png)

Ventana principal (**«MesaLibre — admin»**) con los menús Archivo, Juegos, Tools y Ventana, y la ventana interna **Juegos**. La barra de herramientas tiene los botones Nuevo, Editar, Eliminar y Refrescar, un cuadro de búsqueda y un selector de orden (Ranking). La tabla muestra ranking, nombre, año, jugadores, duración, complejidad y valoración. Abajo aparecen el total («2.000 juegos»), la paginación («Página 1 de 40») y una barra de estado con el usuario, la API y la ventana activa.

### 3. Nuevo juego (con el listado al lado)
![WPF: nuevo juego](Capturas/WPF/3.png)

Formulario **«Nuevo juego»** abierto junto al listado: la aplicación es MDI y coloca las ventanas en mosaico. Está dividido en tres secciones: *Datos generales* (nombre\*, descripción, año, URL de imagen), *Partida* (jugadores\*, duración\*, edad mínima\*, complejidad\* de 0 a 5) y *Clasificación* (categorías y mecánicas con casillas y botón *+ Añadir*). Los campos con \* son obligatorios.

### 4. Nuevo juego (parte inferior del formulario)
![WPF: nuevo juego, clasificación](Capturas/WPF/4.png)

El mismo formulario desplazado hacia abajo. Se ven las listas de **Categorías** y **Mecánicas** con casillas y un contador («Ninguna seleccionada»), el campo **Diseñadores (separados por comas)** y los botones Guardar y Cancelar.

### 5. Editar un juego
![WPF: editar Ark Nova](Capturas/WPF/5.png)

Con *Ark Nova* seleccionado en el listado se abre **«Editar: Ark Nova»**. En la cabecera aparecen datos de solo lectura (ranking BGG #3, valoración 8,54 con 54.528 votos, Id BGG 342942) y debajo el formulario con los datos actuales: descripción, año 2021, 1–4 jugadores, 90–150 min, 14 años y complejidad 3,79.

### 6. Configuración: importar datos de Kaggle
![WPF: importar datos](Capturas/WPF/6.png)

Ventana **Configuración**, sección *Importar datos de Kaggle*. Indica el origen actual de los datos (MySql, 2.000 juegos) y permite elegir el destino de la importación: **Memoria (DataSet)** o **MySQL**. Avisa de que se sustituyen todos los juegos del destino y de que ese destino pasa a ser el origen de datos de la aplicación. Incluye el botón *Importar*.

### 7. Asistente MCP
![WPF: asistente MCP](Capturas/WPF/7.png)

Ventana **Asistente MCP** abierta junto a la de Configuración. Es un chat con un cuadro de texto y el botón *Enviar*. En el ejemplo, la pregunta «4 juegos al azar» no se puede resolver con ninguna herramienta (`[sin tool]`) y el asistente propone preguntas de ejemplo.

### 8. Sesión con un usuario sin permisos de administrador
![WPF: usuario normal](Capturas/WPF/8.png)

Sesión iniciada como **`irene`** con rol *Usuario* (lo indica la barra de estado). En el menú **Tools**, la opción *Configuración / Importar datos* está **desactivada** y solo se puede usar *Asistente MCP* (atajo `Ctrl+M`). La importación queda reservada a los administradores.
