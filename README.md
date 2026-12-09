# Torneo Multiverso

Juego de pelea de plataformas en 2D inspirado en Super Smash Bros., hecho en Unity 6 como proyecto final de **Programación de Video Juegos (INF-910-001)** en UTESA, con el maestro Iván Mendoza.

Doce luchadores de cuatro mundos distintos pelean en un torneo. Cada golpe sube el porcentaje de daño del rival, y mientras más alto está, más lejos sale volando. Gana el último que conserve vidas.

## Equipo

| Integrante | Matrícula |
| --- | --- |
| Edwin Jesús Flete Cruz | 1-22-1805 |
| Wascar Pujols | 1-22-0075 |
| Angel Baez | 1-22-0074 |

## Cómo jugar

1. Descargar el .zip de la sección [Releases](https://github.com/WingsOfRebel/TorneoMultiverso/releases).
2. Descomprimirlo y abrir el .exe. La carpeta que termina en `_Data` tiene que quedarse al lado del .exe.

Se juega de 2 a 4 jugadores, mezclando teclado, mandos y bots. En el menú se elige cuántos jugadores, quién usa cada control, las vidas, el luchador y el escenario (o aleatorio).

### Controles

| Acción | Teclado 1 | Teclado 2 | Mando (PlayStation / Xbox) |
| --- | --- | --- | --- |
| Moverse | A / D | ← / → | Stick izquierdo o cruceta |
| Saltar (doble salto en el aire) | W | ↑ | Cruz / A |
| Bajar de plataforma, caída rápida | S | ↓ | Abajo |
| Ataque (dirección + ataque cambia el golpe) | F | K o Num1 | Cuadrado / X |
| Smash (mantener ataque para cargar) | F | K o Num1 | Mantener Cuadrado / X, o stick derecho |
| Onda de energía (especial solo) | G | L o Num2 | Triángulo / Y o Círculo / B |
| Especial propio (lado + especial) | A/D + G | ←/→ + L | Lado + Triángulo / Círculo |
| Recuperación (arriba + especial) | W + G | ↑ + L | Arriba + Triángulo / Círculo |
| Contraataque | S + G | ↓ + L | Abajo + Triángulo / Y o Círculo / B |
| Ataque en carrera | Correr + F | Correr + K | Correr + Cuadrado / X |
| Escudo (escudo + lado = rodar; hay que esperar un momento para volver a rodar) | H | Ñ o Num3 | L1, R1, L2 o R2 |
| Pausa | Esc | Esc | Options / Start |

## Abrir el proyecto

- Unity **6000.6.4f1** (o una 6.x cercana) con la plantilla Universal 2D.
- Abrir la carpeta del proyecto desde Unity Hub.
- Correr el menú **Torneo > Construir todo**. Esto configura los sprites y crea los luchadores, los escenarios, el catálogo y las escenas `00 Menu` y `01 Combate`. Hay que volver a correrlo cada vez que se cambie algún dato en `Assets/Editor/ConstruirTorneo.cs`.
- Abrir `Assets/Scenes/00 Menu.unity` y darle Play.

## Estructura

```
Assets/
  Arte/          Sprites de luchadores, efectos, fondos, tiles y la fuente
  Editor/        ConstruirTorneo.cs: arma todo el contenido y las escenas
  Resources/     Catálogo, datos de los sprites (luchadores.json), música, efectos y narrador
  Scripts/
    Combate/     Luchador, Combate, IA, cámara, proyectiles, escenario y efectos
    Datos/       DatosLuchador, Catalogo y Partida
    Entrada/     Teclado, mandos y los "botones" del bot
    Menu/        Menú principal, selección de personaje y de escenario
    Nucleo/      Sonido y narrador
    UI/          Funciones para crear la interfaz por código
```

## Créditos

- Personajes, efectos y fondos: paquetes gratuitos de [CraftPix.net](https://craftpix.net/) (3 Character Sprite Sheets, Free Shinobi Sprites, Free Vampire Pixel Sprites, Free Gangster Pixel Character Sprite Sheets y Free Pixel Art Fantasy Game Battlegrounds).
- Narrador: [Mr. Happy - Video Game Announcer](https://opengameart.org/content/mr-happy-video-game-announcer) por VoiceBosch, licencia CC-BY-SA 4.0.
- Fuente: Press Start 2P por CodeMan38, licencia SIL Open Font License (`Assets/Arte/Fuentes/OFL.txt`).
- Tiles de los escenarios, onda de energía y destellos: pixel art propio, hecho por código.
- Música y efectos de sonido: generados por código por el equipo.
