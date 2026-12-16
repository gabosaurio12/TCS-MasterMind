# Casos de prueba: desconexiones en partida

Pruebas manuales con dos clientes (J1, J2) y el servidor en Windows.

Cada modo usa un ViewModel distinto, así que el manejo de errores y de navegación puede variar:

- **Intentos**: `MatchTriesViewModel` (`MatchPages/MatchTries/`).
- **Contrarreloj**: `MatchTimeTrialViewModel` (`MatchPages/MatchTimeTrial/`).

Cada caso indica su modo en el título y, si el resultado difiere, sus esperados por separado.

## Preparación

- Servidor en un equipo. J1 y J2 en la misma sala, ambos marcan Ready y la partida arranca.
- Para simular un corte: desactivar el Wi-Fi o desconectar el cable del equipo afectado. Restaurar la red después de cada caso.
- Antes de cada caso, reiniciar el servidor y crear una sala nueva.
- Revisar `mastermind.log` del servidor y de cada cliente después de cada caso.

## Tiempos de referencia (código actual)

| Concepto | Valor |
| --- | --- |
| Detección de inactividad WCF del servicio Match | 1 s |
| Reintento de reconexión del cliente | 10 s desde la detección del fallo, primer intento inmediato y después uno por segundo |
| Gracia de partida en el servidor | 15 s |
| Gracia de lobby (sala) en el servidor | 15 s |
| Duración de contrarreloj | Fácil 60 s, Normal 30 s, Difícil 15 s, Enigma 10 s |

## Matriz de casos

| ID | Caso | Intentos | Contrarreloj |
| --- | --- | --- | --- |
| D1 | Se apaga la red del servidor con ambos en partida | Sí | Sí |
| D2 | Se apaga la red de J1 con ambos en partida | Sí | Sí |
| D3 | Se apaga la red de J2 con ambos en partida | Sí | Sí |
| D4 | Se apaga la red de ambos clientes | Sí | Sí |
| D5 | Un jugador termina y espera; se corta la red del rival | Sí | N/A |
| D6 | Un jugador termina y espera; se corta la red del servidor | Sí | N/A |
| D7 | El tiempo se acaba para ambos | N/A | Sí |
| D8 | El tiempo se acaba para ambos y el servidor está desconectado | N/A | Sí |
| D9 | El tiempo se acaba para ambos y J1 no tiene conexión | N/A | Sí |

**N/A en contrarreloj para D5 y D6:** el primer acierto resuelve la ronda al instante, así que no existe la espera de un jugador que ya terminó. Esa espera solo ocurre en Intentos.

**N/A en intentos para D7 a D9:** no hay reloj.

## Resultados esperados generales

- Cuando se detecta la caída del canal, aparece "Reconectando con el servidor" antes de iniciar los reintentos. La detección por inactividad WCF puede tardar hasta 1 s; después, el cliente reintenta durante 10 s. Si no reconecta, vuelve a **MainPage** con el estado no verificable. Este resultado es igual en ambos modos.
- Si la partida se cancela por la gracia de 15 s del servidor, el rival vuelve a **RoomPage** con "La partida se canceló y nadie gana". No hay ganador ni records.
- Un jugador que perdió la conexión sale de la sala. Si reconecta después de la cancelación, llega a **RoomsPage**.

## Detalle de casos

### D1. Servidor sin red, ambos en partida

**Intentos (`MatchTriesViewModel`)**
1. Partida activa; ambos envían intentos.
2. Apagar la red del servidor y esperar más de 15 s en ambos clientes.

Esperado: ambos muestran "Reconectando con el servidor" y, si no reconectan tras la ventana de 10 s, vuelven a **MainPage** con el estado no verificable.
Al restaurar la red, la partida no debe seguir activa: ambos quedan fuera de la sala.

Resultado: ambos vuelven a **MainPage** con "El servidor está desconectado".
Al restaurar la red, ambos pueden unirse de nuevo a la misma sala.

**Contrarreloj (`MatchTimeTrialViewModel`)**
1. Reloj corriendo en ambos.
2. Apagar la red del servidor y esperar más de 15 s en ambos clientes.

Esperado: ambos muestran "Reconectando con el servidor" y, si no reconectan tras la ventana de 10 s, vuelven a **MainPage** con el estado no verificable.
Al reiniciar el servidor con la red restaurada, la ronda vencida se resuelve como empate (`MatchRestorer`). La sala no debe quedar con el reloj en 00:00.

Resultado: Al abrir por primera vez la sala se quedaron ambos jugadores esperando. Nunca inició el contador.
Log:
2026-12-09 15:28:18,341 [5] WARN  MasterMind_Client.ViewModels.Pages.RoomsPages.RoomPageViewModel - The lobby channel faulted while the player was in a room.


### D2. Red de J1 cortada, J2 conectado

**Intentos (`MatchTriesViewModel`)**
1. Partida activa en ambos. Apagar la red de J1 y esperar más de 15 s.

Esperado en J2: vuelve a **RoomPage** con "La partida se canceló y nadie gana".
Esperado en J1: a los 10 s vuelve a **MainPage** con "El servidor está desconectado". Si reconecta después de la cancelación, llega a **RoomsPage**.

**Contrarreloj (`MatchTimeTrialViewModel`)**
1. Reloj corriendo en ambos. Apagar la red de J1 y esperar más de 15 s.

Esperado en J2: vuelve a **RoomPage** con "La partida se canceló y nadie gana".
Esperado en J1: a los 10 s vuelve a **MainPage** con "El servidor está desconectado". Si reconecta después de la cancelación, llega a **RoomsPage**.

### D3. Red de J2 cortada, J1 conectado

Igual que D2, con los jugadores invertidos. Mismos esperados en cada modo.

### D4. Red de ambos cortada

**Intentos (`MatchTriesViewModel`)**
1. Partida activa. Apagar la red de J1 y de J2 a la vez.

Esperado: ambos vuelven a **MainPage** con "El servidor está desconectado". El servidor cancela la partida al vencer la gracia. Comprobar que la sala no queda con jugadores fantasma en la lista de salas.

**Contrarreloj (`MatchTimeTrialViewModel`)**
1. Reloj corriendo. Apagar la red de J1 y de J2 a la vez.

Esperado: ambos vuelven a **MainPage** con "El servidor está desconectado". Comprobar la misma regla de sala limpia.

### D5. Un jugador termina y espera; se corta la red del rival (solo Intentos)

**Intentos (`MatchTriesViewModel`)**
1. J1 acierta o agota sus intentos y muestra "Esperando al rival".
2. J2 sigue jugando. Apagar la red de J2 y esperar más de 15 s.

Esperado en J1: vuelve a **RoomPage** con "La partida se canceló y nadie gana".
Esperado en J2: a los 10 s vuelve a **MainPage**, o a **RoomsPage** si reconecta después de la cancelación.

Nota: J1 no envía llamadas mientras espera. Su enterarse de la cancelación depende del callback que llega desde el servidor, que solo se envía si el servidor detecta la caída de J2.

### D6. Un jugador termina y espera; se corta la red del servidor (solo Intentos)

**Intentos (`MatchTriesViewModel`)**
1. J1 termina y muestra "Esperando al rival".
2. Apagar la red del servidor.

Esperado: si el canal de J1 falla, J1 reintenta 10 s y vuelve a **MainPage** con "El servidor está desconectado".
Si el canal no falla porque J1 no hace llamadas, J1 se queda en "Esperando al rival".

**Brecha conocida:** no hay ping del jugador que terminó. Confirmar el comportamiento real y anotarlo.

### D7. El tiempo se acaba para ambos (solo Contrarreloj)

**Contrarreloj (`MatchTimeTrialViewModel`)**
1. Partida activa; ambos juegan sin acertar.
2. Dejar que el reloj llegue a 0 en ambos.

Esperado: ambos ven "Tiempo agotado" y la ronda termina como empate sin punto. En "Continuar", la ronda vuelve a empezar con el reloj en 00:00 hasta que el servidor reciba `ReadyForRound` de ambos. El reloj no debe quedarse en 0:00 sin que el servidor haya resuelto la ronda.

### D8. El tiempo se acaba para ambos y el servidor está desconectado (solo Contrarreloj)

**Contrarreloj (`MatchTimeTrialViewModel`)**
1. Dejar que el reloj llegue a 0 en ambos.
2. Apagar la red del servidor antes o justo después.

Esperado: cada cliente reintenta 10 s y vuelve a **MainPage** con "El servidor está desconectado".
Al restaurar el servidor, la ronda vencida se resuelve como empate sin dejar la sala en 00:00.

### D9. El tiempo se acaba para ambos y J1 no tiene conexión (solo Contrarreloj)

**Contrarreloj (`MatchTimeTrialViewModel`)**
1. Cortar la red de J1. Dejar que el reloj llegue a 0 en ambos.
2. J2 recibe el resultado de empate.

Esperado en J2: puede continuar con "Continuar" o volver a **RoomPage**. Si J1 sigue sin red, la gracia de 10 s del servidor cancela la partida.
Esperado en J1: a los 10 s vuelve a **MainPage** con "El servidor está desconectado", o a **RoomsPage** si reconecta después de la cancelación.

## Registro de resultados

| ID | Modo | Fecha | Resultado (OK / Falla / Parcial) | Observaciones (líneas de log, pantalla) |
| --- | --- | --- | --- | --- |
| D1 | Intentos | | | |
| D1 | Contrarreloj | | | |
| D2 | Intentos | | | |
| D2 | Contrarreloj | | | |
| D3 | Intentos | | | |
| D3 | Contrarreloj | | | |
| D4 | Intentos | | | |
| D4 | Contrarreloj | | | |
| D5 | Intentos | | | |
| D6 | Intentos | | | |
| D7 | Contrarreloj | | | |
| D8 | Contrarreloj | | | |
| D9 | Contrarreloj | | | |
