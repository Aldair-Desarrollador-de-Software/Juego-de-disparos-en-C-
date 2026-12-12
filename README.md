# 🎯 DISPAROS

Juego de **disparos en 2D con vista cenital** para Windows. Controlas una nave en el centro de la pantalla, apuntas con el ratón y disparas sin parar mientras **oleadas de enemigos** te persiguen. Sobrevive, suma puntos, sube de nivel y supera tu mejor marca.

Está hecho en **C# con Windows Forms (.NET Framework 4.5)**, sin librerías externas ni archivos de imagen o audio: **los gráficos se dibujan con GDI+ y todos los sonidos se generan por código**.

---

## 📸 Captura de pantalla

<p align="center">
  <img src="https://github.com/user-attachments/assets/36602241-27f5-4c7e-a944-915c9c7b1595" width="850" alt="DISPAROS en partida">
</p>

El juego usa un estilo **minimalista** sobre fondo oscuro, con una paleta de pocos colores donde cada elemento se distingue a simple vista:

| Elemento | Color | Descripción |
|----------|-------|-------------|
| **Jugador** | 🟢 Verde menta | Tu nave. Apunta siempre hacia el ratón. Parpadea durante 1.6 s después de recibir daño (invulnerabilidad). |
| **Balas** | 🟡 Amarillo | Disparos rápidos con una pequeña dispersión aleatoria. |
| **Enemigo perseguidor** | 🔴 Rojo | El enemigo básico. |
| **Enemigo veloz** | 🟣 Violeta | Pequeño y muy rápido. |
| **Enemigo tanque** | 🟠 Naranja | Grande, lento y resistente. |
| **Estrellas y partículas** | ⚪ Gris / colores del enemigo | Fondo de estrellas y explosiones de partículas. |

**Información en pantalla (HUD):**

- **Arriba a la izquierda:** tu puntuación (6 dígitos) y el **NIVEL** actual.
- **Arriba al centro:** tus **3 vidas**, representadas con puntos. Los verdes son las vidas que te quedan y los grises, las que perdiste.
- **Arriba a la derecha:** tu **MEJOR** puntuación de la sesión. Si el sonido está silenciado aparece debajo el aviso **SIN SONIDO**.
- Al subir de nivel aparece un letrero grande con **NIVEL N** en el centro.

---

## 🎮 Cómo se juega

1. En la pantalla de título pulsa **ENTER** o haz **clic** para empezar.
2. Muévete y apunta con el ratón. **Mantén presionado** el clic o la barra espaciadora para disparar de forma continua.
3. Los enemigos aparecen **desde fuera de la pantalla** y van hacia ti. Dispárales antes de que te toquen.
4. Cada choque te quita **una vida** (empiezas con **3**). Al perderlas todas, termina la partida.
5. Al terminar verás tu puntuación final y si lograste un **"Nuevo récord"**. Pulsa **ENTER** o haz clic para jugar de nuevo.

### Controles

| Acción | Control |
|--------|---------|
| Moverse | `W` `A` `S` `D` o las flechas ← ↑ ↓ → |
| Apuntar | Mover el **ratón** |
| Disparar | **Clic izquierdo** o `Espacio` (se puede mantener presionado) |
| Empezar / continuar | `Enter` o clic |
| Pausa | `P` o `Esc` |
| Silenciar / activar sonido | `M` |
| Pantalla completa | `F11` o `Alt + Enter` |
| Salir de pantalla completa | `Esc` |

> 💡 El juego se **pausa automáticamente** si cambias a otra ventana, y el cursor del sistema se oculta mientras juegas.

---

## 👾 Enemigos

| Tipo | Resistencia | Velocidad | Puntos |
|------|:-----------:|:---------:|:------:|
| 🔴 **Perseguidor** | 1 impacto | Media | **10** |
| 🟣 **Veloz** | 1 impacto | Alta | **20** |
| 🟠 **Tanque** | 4 impactos | Baja | **50** |

Todos se dirigen hacia tu posición con un movimiento suave, y cada uno **parpadea** al recibir un impacto.

### 📈 Dificultad progresiva

- **Subes de nivel cada 300 puntos.**
- Con cada nivel los enemigos **aparecen más rápido** (el intervalo baja hasta un mínimo de 0.22 s).
- Aumenta la probabilidad de que salgan **enemigos veloces y tanques**.
- Los enemigos ganan **velocidad** hasta el nivel 12.

---

## ✨ Características

- 🖱️ **Apuntado libre con el ratón** y movimiento con aceleración e inercia.
- 🔫 **Disparo automático** al mantener presionado, con retroceso suave.
- 💥 **Partículas y temblor de pantalla** en explosiones y golpes.
- 🔊 **Efectos de sonido sintetizados por código** (disparo, impacto, explosión, daño, fin del juego, nuevo nivel e inicio), que se pueden superponer.
- 🖥️ **Escala a cualquier tamaño de ventana**: el juego usa un mundo virtual de 1280 × 720 que se ajusta a la ventana (con barras negras si hace falta) y admite **pantalla completa**.
- ⏸️ **Pausa** manual y automática.
- 🏆 **Mejor puntuación** de la sesión.

---

## 🧰 Tecnologías

| Tecnología | Uso |
|------------|-----|
| C# | Lenguaje principal |
| Windows Forms | Ventana y entrada de teclado y ratón |
| System.Drawing (GDI+) | Dibujo de todo el juego con doble búfer |
| `winmm.dll` (waveOut) | Reproducción de sonidos con varios canales |
| .NET Framework 4.5 | Plataforma de ejecución |

---

## 📁 Estructura del proyecto

```
Juego-de-disparos-en-C-/
├── README.md
├── Disparos.zip                # Copia comprimida del proyecto
└── Disparos/
    ├── Disparos.sln            # Solución de Visual Studio
    └── Disparos/
        ├── Disparos.csproj     # Archivo de proyecto
        ├── Program.cs          # Punto de entrada
        ├── Game.cs             # Juego completo: estados, lógica, entrada y dibujo
        └── Sfx.cs              # Generador de sonidos y reproductor multicanal
```

### Cómo funciona

- **Estados del juego:** `Title`, `Playing`, `Paused` y `Over`.
- **Bucle principal:** un temporizador de **15 ms** calcula el tiempo transcurrido entre cuadros (`dt`) para que el movimiento sea igual en cualquier equipo.
- **Colisiones:** se resuelven por distancia entre círculos (jugador–enemigo y bala–enemigo).
- **`Sfx.cs`:** genera las formas de onda en memoria y las reproduce mediante `waveOut`, con varios canales por sonido para que se oigan juntos los disparos rápidos y las explosiones.

---

## ▶️ Cómo ejecutarlo

### Requisitos

- Windows 7 o superior.
- [Visual Studio](https://visualstudio.microsoft.com/) (2012 o superior, incluida la edición Community) con soporte para **.NET Framework 4.5**.

### Pasos

1. Clona el repositorio:
   ```bash
   git clone https://github.com/Aldair-Desarrollador-de-Software/Juego-de-disparos-en-C-.git
   ```
2. Abre `Disparos/Disparos.sln` con Visual Studio.
3. Pulsa **F5** para compilar y ejecutar.

No necesita instalar paquetes ni archivos adicionales.

---

## 🛠️ Personalización

Todo está en `Game.cs`:

| Qué quieres cambiar | Dónde |
|---------------------|-------|
| Vidas iniciales | `ResetGame()` → `lives = 3` |
| Velocidad máxima del jugador | `Update()` → `maxSpeed` (380) |
| Cadencia de disparo | `Update()` → `fireCd = 0.11f` |
| Velocidad de las balas | `Shoot()` → `speed` (980) |
| Duración de la invulnerabilidad | `HurtPlayer()` → `invuln = 1.6f` |
| Puntos por nivel | `CheckLevel()` → `score / 300` |
| Tipos y estadísticas de enemigos | `SpawnEnemy()` |
| Colores | Constantes `CPlayer`, `CBullet`, `CChaser`, `CFast`, `CTank` |
| Sonidos | Constructor → llamadas a `Sfx.Make(...)` |

---

## 🚀 Ideas para mejorar

- Guardar la mejor puntuación en un archivo para conservarla entre sesiones.
- Potenciadores (disparo múltiple, escudo, vida extra).
- Jefes al final de ciertos niveles.
- Armas distintas.
- Música de fondo generada por código.
- Soporte para mando.
- Tabla de mejores puntuaciones.

---

## 📄 Licencia

Proyecto con fines educativos y de entretenimiento. Agrega aquí la licencia de tu preferencia (por ejemplo, MIT).
