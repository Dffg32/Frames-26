# 2D_Game

Proyecto de **Juegardo**: un juego de plataformas 2D hecho en **Unity** con un servidor propio en
**ASP.NET Core** para las cuentas, las partidas guardadas y el ranking.

## Estructura

Las carpetas siguen la estructura estándar de cada framework: la de Unity para el juego y la de
ASP.NET Core para el servidor.

```
2D_Game/
├── Assets/                      Todo lo que forma parte del juego (carpeta estándar de Unity)
│   ├── Scenes/                  Escenas (SampleScene es la que se compila)
│   ├── Scripts/                 Código del juego, agrupado por áreas
│   │   ├── Core/                Arranque y reglas generales
│   │   │   ├── Game.cs              Construye el mundo desde su mapa de texto, HUD, vidas y puntos
│   │   │   ├── Worlds.cs            Los 4 mundos: mapa, colores del cielo y estilo del suelo
│   │   │   └── SaveSystem.cs        Datos de una partida y copia local en partida.json
│   │   ├── Player/              El jugador
│   │   │   ├── PlayerController.cs  Movimiento, saltos, power-ups, daño y muerte
│   │   │   └── Fireball.cs          Bolas de fuego que lanza el héroe
│   │   ├── Enemies/             Enemigos y lo que hace daño
│   │   │   ├── Enemy.cs             Slime, erizo, murciélago, rana, cactus y fantasma
│   │   │   ├── Boss.cs              Jefe final del castillo
│   │   │   ├── Ember.cs             Chispas que saltan de la lava
│   │   │   ├── Projectile.cs        Disparos en línea recta (semillas, fuego del jefe)
│   │   │   └── Hazard.cs            Marca lo que hace daño al tocarlo
│   │   ├── Level/               Objetos del nivel
│   │   │   ├── BonusBlock.cs        Bloques bonus (monedas y power-ups)
│   │   │   ├── Brick.cs             Bloques de piedra rompibles
│   │   │   ├── PowerUp.cs           Baya, guindilla y estrella
│   │   │   ├── Coin.cs · Goal.cs · Lava.cs
│   │   │   └── Mover.cs             Colisión compartida de lo que se mueve solo
│   │   ├── Art/                 Gráficos dibujados por código (no hay imágenes)
│   │   │   ├── ArtCanvas.cs         Motor de dibujo vectorial: formas, degradados, contornos
│   │   │   ├── SpriteBook.cs        Todos los dibujos del juego
│   │   │   └── PixelArt.cs          Convierte los dibujos en sprites de Unity
│   │   ├── UI/                  Menús y texto en pantalla
│   │   │   ├── MainMenu.cs          Menú principal: jugar, guardado, ranking y salir
│   │   │   └── TextDrawing.cs       Estilo común del texto
│   │   ├── Network/             Comunicación con el servidor
│   │   │   └── ApiClient.cs         Peticiones a la API REST
│   │   ├── Admin/               Modo administrador (usuario admin, solo afecta a la partida local)
│   │   │   ├── AdminMode.cs         Comprueba las credenciales (guarda solo el hash de la contraseña)
│   │   │   └── AdminPanel.cs        Panel (F1): power-ups, enemigos, mundos, puntos, monedas y vidas
│   │   └── Editor/              Herramientas del editor (carpeta especial de Unity, no va en el juego)
│   │       ├── BuildGame.cs         Menú Juegardo → Crear .exe para Windows
│   │       ├── LevelPreview.cs      Muestra el nivel en la vista Scene sin darle a Play
│   │       └── NetworkSettings.cs   Permite HTTP local en las builds de desarrollo
│   ├── Settings/                Ajustes de render (URP 2D) y de entrada
│   └── Welcome/                 Página de bienvenida de la plantilla 2D de Unity
├── Packages/                    Paquetes de Unity que usa el proyecto
├── ProjectSettings/             Configuración del proyecto de Unity
├── Servidor/                    API REST en ASP.NET Core (ver Servidor/README.md)
└── Docs/                        Documentación
    ├── Documentacion_Framework.md   Documentación completa: servidor, cliente Unity y ejecución
    ├── Resultado_Aprendizaje_1.md   Cómo cumple el proyecto cada criterio de evaluación
    └── capturas/                    Capturas de pantalla que usa la documentación
```

## Documentación

- [Documentación del proyecto](Docs/Documentacion_Framework.md): dónde está cada funcionalidad, cómo
  se crean rutas y componentes nuevos, base de datos, seguridad, gráficos, panel de administrador
  y cómo compilar el `.exe`.
- [Resultado de Aprendizaje 1](Docs/Resultado_Aprendizaje_1.md): tabla de evaluación y cómo se
  cumple cada criterio.
- [Servidor](Servidor/README.md): estructura y rutas de la API.

## Cómo se ejecuta

- **Servidor:** `Servidor/iniciar-servidor.bat` (escucha en `http://localhost:5080`).
- **Juego en el editor:** abre la escena `Assets/Scenes/SampleScene` y pulsa Play. No hace falta
  colocar nada en la escena: `Game.cs` se crea solo al empezar.
- **Juego compilado:** menú **Juegardo → Crear .exe para Windows** (se genera en `Build/Juegardo`,
  con el lanzador `Jugar.bat`; el servidor se publica en `Build/Juegardo/Servidor` con `dotnet publish`).
- **Administrador:** en GUARDADO, inicia sesión con `admin` / `admin12345`; F1 abre el panel.
