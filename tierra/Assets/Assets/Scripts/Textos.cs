using System.Collections.Generic;
using System.Globalization;

// El valor 1 se mantiene para conservar el idioma elegido en versiones anteriores.
public enum Idioma { Espanol = 0, Valenciano = 1, Ingles = 2 }

// Textos visibles del juego. Los nombres originales de Levels se conservan para los guardados y las pruebas.
public static class Textos
{
    public const string NombreJuego = "L'horta";

    static readonly Dictionary<string, string[]> textos = new Dictionary<string, string[]>
    {
        { "menu.choose", new[] { "ELIGE CÓMO JUGAR", "TRIA COM JUGAR", "CHOOSE HOW TO PLAY" } },
        { "menu.play", new[] { "Jugar", "Jugar", "Play" } },
        { "menu.continue", new[] { "Continuar · Mundo {0} · Nivel {1}", "Continuar · Món {0} · Nivell {1}", "Continue · World {0} · Level {1}" } },
        { "menu.online", new[] { "Multijugador por puntos", "Multijugador per punts", "Multiplayer points" } },
        { "menu.onlineHint", new[] { "Online o LAN · 10 puzles · hasta {0} jugadores", "En línia o LAN · 10 puzles · fins a {0} jugadors", "Online or LAN · 10 puzzles · up to {0} players" } },
        { "menu.levels", new[] { "Niveles", "Nivells", "Levels" } },
        { "menu.levelsHint", new[] { "Elige un mundo y un nivel", "Tria un món i un nivell", "Choose a world and a level" } },
        { "menu.settings", new[] { "Ajustes", "Configuració", "Settings" } },
        { "menu.settingsHint", new[] { "Sonido, pantalla e idioma", "So, pantalla i idioma", "Sound, display and language" } },
        { "menu.exit", new[] { "Cerrar juego", "Tancar el joc", "Quit game" } },
        { "menu.kicker", new[] { "LA HUERTA TE ESPERA", "L'HORTA T'ESPERA", "THE GARDEN AWAITS" } },
        { "menu.tagline", new[] { "Moja toda la tierra con los cubos justos", "Mulla tota la terra amb els poals justos", "Water all the soil with just enough buckets" } },
        { "menu.stats", new[] { "5 MUNDOS · 90 NIVELES", "5 MONS · 90 NIVELLS", "5 WORLDS · 90 LEVELS" } },
        { "common.world", new[] { "Mundo {0}", "Món {0}", "World {0}" } },
        { "common.level", new[] { "Nivel {0}", "Nivell {0}", "Level {0}" } },
        { "common.round", new[] { "Ronda {0}", "Ronda {0}", "Round {0}" } },
        { "common.remaining", new[] { "faltan {0}", "en falten {0}", "{0} left" } },
        { "common.wet", new[] { "¡todo mojado!", "tot mullat!", "all watered!" } },
        { "common.close", new[] { "Cerrar", "Tancar", "Close" } },
        { "common.back", new[] { "Volver", "Tornar", "Back" } },
        { "common.cancel", new[] { "Cancelar", "Cancel·lar", "Cancel" } },
        { "common.exit", new[] { "Salir", "Eixir", "Exit" } },
        { "common.menu", new[] { "Menú", "Menú", "Menu" } },
        { "common.tutorial", new[] { "Tutorial", "Tutorial", "Tutorial" } },
        { "common.undo", new[] { "Deshacer", "Desfer", "Undo" } },
        { "common.restart", new[] { "Reiniciar", "Reiniciar", "Restart" } },
        { "common.retry", new[] { "Reintentar", "Tornar a provar", "Retry" } },
        { "common.retryShort", new[] { "Reintentar", "Repetir", "Retry" } },
        { "common.settingsShort", new[] { "Ajustes", "Ajustos", "Settings" } },
        { "common.repeat", new[] { "Repetir", "Repetir", "Replay" } },
        { "common.next", new[] { "Siguiente", "Següent", "Next" } },
        { "common.backFirst", new[] { "Volver al 1", "Tornar al 1", "Back to 1" } },
        { "common.yes", new[] { "Sí", "Sí", "Yes" } },
        { "common.no", new[] { "No", "No", "No" } },
        { "hud.worldLevel", new[] { "Mundo {0} · Nivel {1}/{2} · {3}", "Món {0} · Nivell {1}/{2} · {3}", "World {0} · Level {1}/{2} · {3}" } },
        { "hint.extra", new[] { "Extra: tierra árida (2 cubos), muros y hielo permanente; planifica antes de colocar", "Extra: terra àrida (2 poals), murs i gel permanent; planifica abans de col·locar", "Extra: dry soil (2 buckets), walls and permanent ice; plan before placing" } },
        { "hint.winter", new[] { "Invierno: los cubos se congelan y no se pueden recoger ni deshacer", "Hivern: els poals es congelen i no es poden recollir ni desfer", "Winter: buckets freeze and cannot be picked up or undone" } },
        { "hint.iceRetry", new[] { "El hielo no se mueve: pulsa Reintentar para probar otra posición", "El gel no es mou: prem Tornar a provar per a provar una altra posició", "Ice cannot move: tap Retry to try another position" } },
        { "hint.iceRestart", new[] { "El hielo no se mueve: reinicia el nivel si necesitas probar otra posición", "El gel no es mou: reinicia el nivell si necessites provar una altra posició", "Ice cannot move: restart the level to try another position" } },
        { "hint.first", new[] { "Toca la tierra para echar un cubo de agua", "Toca la terra per a abocar un poal d'aigua", "Tap the soil to place a water bucket" } },
        { "hint.range", new[] { "Cada cubo moja 2 casillas alrededor. Faltan {0} por mojar", "Cada poal mulla 2 caselles al voltant. En falten {0} per a mullar", "Each bucket waters 2 tiles around it. {0} left to water" } },
        { "hint.noCubes", new[] { "Sin cubos: toca un cubo puesto para recogerlo y ponerlo en otro sitio", "Sense poals: toca un poal col·locat per a recollir-lo i posar-lo en un altre lloc", "No buckets left: tap a placed bucket to pick it up and move it" } },
        { "hint.removeMobile", new[] { "Toca un cubo puesto (o mantén pulsado) para recogerlo", "Toca un poal col·locat (o mantén premut) per a recollir-lo", "Tap a placed bucket (or hold) to pick it up" } },
        { "hint.removeDesktop", new[] { "Toca un cubo puesto, o clic derecho, para recogerlo", "Toca un poal col·locat, o fes clic dret, per a recollir-lo", "Tap a placed bucket, or right-click, to pick it up" } },
        { "hint.summer", new[] { "Tierra agrietada: necesita 2 cubos distintos que lleguen hasta ella", "Terra esquerdada: necessita 2 poals diferents que hi arriben", "Cracked soil needs 2 different buckets that reach it" } },
        { "hint.summerSecond", new[] { "Un cubo sobre tierra árida cuenta como uno: necesita otro distinto", "Un poal sobre terra àrida compta com un: en necessita un altre de diferent", "A bucket on dry soil counts as one: it needs another different bucket" } },
        { "hint.autumn", new[] { "Las piedras muro cortan el agua: la tierra de detrás no se moja", "Les pedres mur tallen l'aigua: la terra de darrere no es mulla", "Stone walls block water: soil behind them stays dry" } },
        { "msg.rock", new[] { "Las rocas no se pueden mojar", "Les roques no es poden mullar", "Rocks cannot be watered" } },
        { "msg.wall", new[] { "Las piedras muro no se mojan: cortan el agua", "Les pedres mur no es mullen: tallen l'aigua", "Stone walls cannot be watered: they block water" } },
        { "msg.noCubesIce", new[] { "¡Sin cubos! El hielo no se mueve; reinicia para probar otra vez", "Sense poals! El gel no es mou; reinicia per a tornar a provar", "No buckets left! Ice cannot move; restart to try again" } },
        { "msg.noCubes", new[] { "¡Sin cubos! Toca uno puesto para moverlo", "Sense poals! Toca un poal col·locat per a moure'l", "No buckets left! Tap a placed bucket to move it" } },
        { "msg.arid", new[] { "Tierra árida: falta otro cubo distinto que llegue hasta aquí", "Terra àrida: falta un altre poal diferent que hi arribe", "Dry soil: another different bucket must reach it" } },
        { "msg.frozen", new[] { "El agua está congelada: no puedes recoger este cubo", "L'aigua està congelada: no pots recollir este poal", "The water is frozen: you cannot pick up this bucket" } },
        { "msg.wet", new[] { "¡Toda la tierra mojada! Los cultivos crecen solos", "Tota la terra mullada! Els cultius creixen sols", "All the soil is watered! The crops grow by themselves" } },
        { "msg.undoIce", new[] { "El hielo no se puede deshacer: reinicia el nivel para empezar de nuevo", "El gel no es pot desfer: reinicia el nivell per a començar de nou", "Ice cannot be undone: restart the level to begin again" } },
        { "msg.undoNone", new[] { "Nada que deshacer", "Res a desfer", "Nothing to undo" } },
        { "msg.unlockAll", new[] { "Todos los {0} niveles desbloqueados", "Tots els {0} nivells desbloquejats", "All {0} levels unlocked" } },
        { "msg.unlockOff", new[] { "Desbloqueo desactivado: se conserva tu progreso", "Desbloqueig desactivat: es conserva el teu progrés", "Unlock disabled: your progress is kept" } },
        { "msg.level", new[] { "Nivel {0}: {1}", "Nivell {0}: {1}", "Level {0}: {1}" } },
        { "win.title", new[] { "¡Cosecha completa!", "Collita completa!", "Harvest complete!" } },
        { "win.world", new[] { "¡Mundo {0} completado!", "Món {0} completat!", "World {0} complete!" } },
        { "win.game", new[] { "¡Juego completado!", "Joc completat!", "Game complete!" } },
        { "win.all", new[] { "¡Has superado todos los mundos!", "Has superat tots els mons!", "You cleared every world!" } },
        { "win.farmer", new[] { "Eres un gran agricultor", "Eres un gran agricultor", "You are a great farmer" } },
        { "win.waiting", new[] { "Te espera el Mundo {0}: {1}", "T'espera el Món {0}: {1}", "World {0} awaits: {1}" } },
        { "win.level", new[] { "Nivel {0} superado", "Nivell {0} superat", "Level {0} cleared" } },
        { "win.extra", new[] { "¡Todas las mecánicas superadas en un solo campo!", "Totes les mecàniques superades en un sol camp!", "All mechanics cleared in a single field!" } },
        { "win.summer", new[] { "¡Toda la tierra, incluso la árida, está mojada!", "Tota la terra, fins i tot l'àrida, està mullada!", "All the soil, even the dry soil, is watered!" } },
        { "win.winter", new[] { "¡Toda la tierra mojada, incluso con el hielo!", "Tota la terra mullada, fins i tot amb el gel!", "All the soil is watered, even with the ice!" } },
        { "win.normal", new[] { "Toda la tierra fértil está mojada", "Tota la terra fèrtil està mullada", "All fertile soil is watered" } },
        { "selector.locked", new[] { "  (bloqueado)", "  (bloquejat)", "  (locked)" } },
        { "tutorial.title", new[] { "Cómo jugar", "Com jugar", "How to play" } },
        { "tutorial.summerTitle", new[] { "Mundo 2: la tierra árida", "Món 2: la terra àrida", "World 2: dry soil" } },
        { "tutorial.autumnTitle", new[] { "Mundo 3: la piedra muro", "Món 3: la pedra mur", "World 3: stone walls" } },
        { "tutorial.winterTitle", new[] { "Mundo 4: el agua se congela", "Món 4: l'aigua es congela", "World 4: water freezes" } },
        { "tutorial.extraTitle", new[] { "Mundo 5: todas las mecánicas", "Món 5: totes les mecàniques", "World 5: all mechanics" } },
        { "tutorial.spring.0", new[] { "Objetivo: moja toda la tierra marrón", "Objectiu: mulla tota la terra marró", "Goal: water all the brown soil" } },
        { "tutorial.spring.1", new[] { "Toca la tierra para echar un cubo de agua", "Toca la terra per a abocar un poal d'aigua", "Tap the soil to place a water bucket" } },
        { "tutorial.spring.2", new[] { "Cada cubo moja 2 casillas a su alrededor", "Cada poal mulla 2 caselles al voltant", "Each bucket waters 2 tiles around it" } },
        { "tutorial.spring.3", new[] { "Las rocas no se pueden mojar", "Les roques no es poden mullar", "Rocks cannot be watered" } },
        { "tutorial.spring.4", new[] { "Tienes pocos cubos: ¡piensa bien dónde ponerlos!", "Tens pocs poals: pensa bé on posar-los!", "You have few buckets: choose their spots carefully!" } },
        { "tutorial.spring.5", new[] { "Con toda la tierra mojada, los cultivos crecen solos", "Amb tota la terra mullada, els cultius creixen sols", "Once all soil is watered, the crops grow by themselves" } },
        { "tutorial.spring.6", new[] { "¡Y así se gana el nivel!", "I així es guanya el nivell!", "That's how you clear the level!" } },
        { "tutorial.autumn.0", new[] { "En otoño aparecen las piedras muro", "A la tardor apareixen les pedres mur", "Stone walls appear in autumn" } },
        { "tutorial.autumn.1", new[] { "Echa un cubo justo debajo del muro...", "Aboca un poal just davall del mur...", "Place a bucket just below the wall..." } },
        { "tutorial.autumn.2", new[] { "...el muro corta el agua: la tierra de detrás no se moja", "...el mur talla l'aigua: la terra de darrere no es mulla", "...the wall blocks water: the soil behind it stays dry" } },
        { "tutorial.autumn.3", new[] { "Moja esa tierra desde el otro lado", "Mulla eixa terra des de l'altre costat", "Water that soil from the other side" } },
        { "tutorial.autumn.4", new[] { "¡Todo mojado! Las calabazas crecen solas", "Tot mullat! Les carabasses creixen soles", "All watered! The pumpkins grow by themselves" } },
        { "tutorial.autumn.5", new[] { "Usa los muros a tu favor... ¡o rodéalos!", "Utilitza els murs al teu favor... o volta'ls!", "Use walls to your advantage... or go around them!" } },
        { "tutorial.summer.0", new[] { "En verano, la tierra agrietada está árida", "A l'estiu, la terra esquerdada està àrida", "In summer, cracked soil is dry" } },
        { "tutorial.summer.1", new[] { "Echa un cubo: el agua llega hasta la casilla árida", "Aboca un poal: l'aigua arriba fins a la casella àrida", "Place a bucket: water reaches the dry tile" } },
        { "tutorial.summer.2", new[] { "Un solo cubo no basta: mira el indicador con un círculo lleno", "Un sol poal no és suficient: mira l'indicador amb un cercle ple", "One bucket is not enough: look for the indicator with one filled circle" } },
        { "tutorial.summer.3", new[] { "Haz que un segundo cubo distinto llegue a la misma casilla", "Fes que un segon poal diferent arribe a la mateixa casella", "Make a second different bucket reach the same tile" } },
        { "tutorial.summer.4", new[] { "¡Los dos círculos llenos! La tierra árida ya está mojada", "Els dos cercles plens! La terra àrida ja està mullada", "Both circles are filled! The dry soil is now watered" } },
        { "tutorial.summer.5", new[] { "Los girasoles crecen cuando toda la tierra está mojada", "Els gira-sols creixen quan tota la terra està mullada", "Sunflowers grow when all soil is watered" } },
        { "tutorial.winter.0", new[] { "En invierno, cada cubo se congela al colocarlo", "A l'hivern, cada poal es congela en col·locar-lo", "In winter, each bucket freezes when placed" } },
        { "tutorial.winter.1", new[] { "Echa un cubo: el hielo sigue regando a su alrededor", "Aboca un poal: el gel continua regant al voltant", "Place a bucket: the ice still waters the surrounding tiles" } },
        { "tutorial.winter.2", new[] { "El copo de nieve marca el cubo congelado", "El floc de neu marca el poal congelat", "A snowflake marks a frozen bucket" } },
        { "tutorial.winter.3", new[] { "No puedes recogerlo ni deshacer para moverlo", "No pots recollir-lo ni desfer per a moure'l", "You cannot pick it up or undo to move it" } },
        { "tutorial.winter.4", new[] { "Planifica los otros cubos; si te equivocas, reinicia el nivel", "Planifica els altres poals; si t'equivoques, reinicia el nivell", "Plan your other buckets; if you make a mistake, restart the level" } },
        { "tutorial.winter.5", new[] { "¡Toda la tierra mojada! Los cultivos de invierno crecen", "Tota la terra mullada! Els cultius d'hivern creixen", "All soil watered! The winter crops grow" } },
        { "tutorial.winter.6", new[] { "El hielo se queda, pero el agua sigue llegando", "El gel es queda, però l'aigua continua arribant", "The ice stays, but the water still reaches the soil" } },
        { "tutorial.extra.0", new[] { "En Extra se combinan riego, tierra árida, muros y hielo", "A Extra es combinen reg, terra àrida, murs i gel", "Extra combines watering, dry soil, walls and ice" } },
        { "tutorial.extra.1", new[] { "Echa el primer cubo: moja la tierra normal y se congela", "Aboca el primer poal: mulla la terra normal i es congela", "Place the first bucket: it waters normal soil and freezes" } },
        { "tutorial.extra.2", new[] { "La tierra árida necesita otro cubo; el muro corta el paso del agua", "La terra àrida necessita un altre poal; el mur talla el pas de l'aigua", "Dry soil needs another bucket; the wall blocks water" } },
        { "tutorial.extra.3", new[] { "El hielo no se recoge ni se deshace: si te equivocas, reinicia", "El gel no es recull ni es desfà: si t'equivoques, reinicia", "Ice cannot be picked up or undone: restart if you make a mistake" } },
        { "tutorial.extra.4", new[] { "Coloca otro cubo desde el otro lado del muro y riega la árida", "Col·loca un altre poal des de l'altre costat del mur i rega l'àrida", "Place another bucket on the other side of the wall to water the dry soil" } },
        { "tutorial.extra.5", new[] { "¡Toda la tierra mojada! La cosecha crece incluso con hielo", "Tota la terra mullada! La collita creix fins i tot amb gel", "All soil watered! The harvest grows even with ice" } },
        { "tutorial.extra.6", new[] { "Planifica los cubos antes de colocarlos: ¡supera el desafío extra!", "Planifica els poals abans de col·locar-los: supera el repte extra!", "Plan your buckets before placing them: beat the extra challenge!" } },
        { "tutorial.again", new[] { "Ver de nuevo", "Tornar a veure", "Watch again" } },
        { "tutorial.play", new[] { "¡A jugar!", "A jugar!", "Let's play!" } },
        { "tutorial.cleared", new[] { "¡Nivel superado!", "Nivell superat!", "Level cleared!" } },
        { "online.title", new[] { "Multijugador", "Multijugador", "Multiplayer" } },
        { "online.modeOnline", new[] { "Online", "En línia", "Online" } },
        { "online.modeOnlineHint", new[] { "por Internet", "per Internet", "over the Internet" } },
        { "online.modeLan", new[] { "LAN", "LAN", "LAN" } },
        { "online.modeLanHint", new[] { "misma red, sin Internet", "mateixa xarxa, sense Internet", "same network, no Internet" } },
        { "online.unavailable", new[] { "El modo online no está incluido en esta compilación. Descarga una versión actualizada del juego.\n\nSi estás compilando el proyecto desde Unity, consulta README.md.", "El mode en línia no està inclòs en esta compilació. Descarrega una versió actualitzada del joc.\n\nSi estàs compilant el projecte des d'Unity, consulta README.md.", "Online mode is not included in this build. Download an updated version of the game.\n\nIf you are building from Unity, see README.md." } },
        { "online.connecting", new[] { "Conectando", "Connectant", "Connecting" } },
        { "online.name", new[] { "Tu nombre", "El teu nom", "Your name" } },
        { "online.create", new[] { "Crear sala nueva", "Crear una sala nova", "Create new room" } },
        { "online.codePrompt", new[] { "— código de la sala —", "— codi de la sala —", "— room code —" } },
        { "online.codePromptLan", new[] { "— código o IP del anfitrión —", "— codi o IP de l'amfitrió —", "— host code or IP —" } },
        { "online.join", new[] { "Unirse", "Unir-se", "Join" } },
        { "online.help", new[] { "Crea una sala y pasa el código. Funciona por Internet.", "Crea una sala i passa el codi. Funciona per Internet.", "Create a room and share the code. Works over the Internet." } },
        { "online.helpLan", new[] { "Misma red Wi-Fi o cable. No hace falta Internet.", "Mateixa xarxa Wi-Fi o cable. No cal Internet.", "Same Wi-Fi or wired network. No Internet needed." } },
        { "online.nameHelp", new[] { "Escribe tu nombre para empezar", "Escriu el teu nom per a començar", "Enter your name to start" } },
        { "online.roomTitle", new[] { "Sala multijugador online", "Sala multijugador en línia", "Online multiplayer room" } },
        { "online.roomTitleLan", new[] { "Sala multijugador LAN", "Sala multijugador LAN", "LAN multiplayer room" } },
        { "online.code", new[] { "Código de la sala", "Codi de la sala", "Room code" } },
        { "online.shareCode", new[] { "Pasa este código a quien quiera unirse", "Passa este codi a qui vulga unir-se", "Share this code with anyone who wants to join" } },
        { "online.loopback", new[] { " · solo este equipo", " · només este equip", " · this device only" } },
        { "online.copyCode", new[] { "Copiar código", "Copiar codi", "Copy code" } },
        { "online.copyIP", new[] { "Copiar IP", "Copiar IP", "Copy IP" } },
        { "online.otherIP", new[] { "Otra IP", "Una altra IP", "Another IP" } },
        { "online.copiedCode", new[] { "Código copiado", "Codi copiat", "Code copied" } },
        { "online.copiedIP", new[] { "IP copiada", "IP copiada", "IP copied" } },
        { "online.pointsShort", new[] { "{0} pt", "{0} pt", "{0} pts" } },
        { "online.roundOf", new[] { "Puzle {0}/{1}", "Puzle {0}/{1}", "Puzzle {0}/{1}" } },
        { "online.tiePoints", new[] { "¡Empate a puntos!", "Empat a punts!", "Tied on points!" } },
        { "online.players", new[] { "Jugadores ({0}/{1})", "Jugadors ({0}/{1})", "Players ({0}/{1})" } },
        { "online.host", new[] { "  · anfitrión", "  · amfitrió", "  · host" } },
        { "online.you", new[] { "  (tú)", "  (tu)", "  (you)" } },
        { "online.waitPlayer", new[] { "Esperando jugador", "Esperant jugador", "Waiting for player" } },
        { "online.startSolo", new[] { "Empezar (solo)", "Començar (sol)", "Start (solo)" } },
        { "online.start", new[] { "¡Empezar!", "Començar!", "Start!" } },
        { "online.waitHost", new[] { "Esperando a que el anfitrión empiece", "Esperant que l'amfitrió comence", "Waiting for the host to start" } },
        { "online.gameOver", new[] { "Fin de la partida", "Fi de la partida", "Game over" } },
        { "online.survives", new[] { "sobrevive", "sobreviu", "survives" } },
        { "online.left", new[] { "se fue", "se'n va anar", "left" } },
        { "online.roundShort", new[] { "ronda {0}", "ronda {0}", "round {0}" } },
        { "online.again", new[] { "Otra partida", "Una altra partida", "Play again" } },
        { "online.hostAgain", new[] { "El anfitrión puede empezar otra", "L'amfitrió pot començar-ne una altra", "The host can start another game" } },
        { "online.countdown", new[] { "Tienes {0} segundos. ¡Cuanto antes, más puntos!", "Tens {0} segons. Com més prompte, més punts!", "You have {0} seconds. The faster, the more points!" } },
        { "online.go", new[] { "¡YA!", "JA!", "GO!" } },
        { "online.spectating", new[] { "Partida empezada · viendo a {0}. Toca otro nombre de arriba para cambiar", "Partida començada · veient {0}. Toca un altre nom de dalt per a canviar", "Game in progress · watching {0}. Tap another name above to switch" } },
        { "online.namePlaceholder", new[] { "Escribe aquí tu nombre", "Escriu ací el teu nom", "Type your name here" } },
        { "online.codePlaceholder", new[] { "Ej.: ABC123", "P. ex.: ABC123", "E.g. ABC123" } },
        { "online.codePlaceholderLan", new[] { "ABC1234 o 192.168.1.42", "ABC1234 o 192.168.1.42", "ABC1234 or 192.168.1.42" } },
        { "online.eliminated", new[] { "La partida ya había empezado: miras hasta la siguiente", "La partida ja havia començat: mires fins a la següent", "The game had already started: watching until the next one" } },
        { "online.resolved", new[] { "¡Resuelto en {0} s! +{1} puntos. Esperando a los demás...", "Resolt en {0} s! +{1} punts. Esperant els altres...", "Solved in {0} s! +{1} points. Waiting for the others..." } },
        { "online.timeout", new[] { "¡Se acabó el tiempo! Esta ronda no suma puntos", "S'ha acabat el temps! Esta ronda no suma punts", "Time's up! No points this round" } },
        { "online.roundEnd", new[] { "Ronda {0} terminada. {1}", "Ronda {0} acabada. {1}", "Round {0} finished. {1}" } },
        { "online.allSolved", new[] { "¡Todos lo han resuelto a tiempo!", "Tots ho han resolt a temps!", "Everyone solved it in time!" } },
        { "online.missed", new[] { "Sin puntos esta ronda: {0}", "Sense punts esta ronda: {0}", "No points this round: {0}" } },
        { "online.winner", new[] { "¡{0} gana!", "{0} guanya!", "{0} wins!" } },
        { "online.tie", new[] { "¡Empate! Nadie sobrevive a la ronda {0}", "Empat! Ningú sobreviu a la ronda {0}", "Tie! No one survives round {0}" } },
        { "online.soloResult", new[] { "Has llegado a la ronda {0}", "Has arribat a la ronda {0}", "You reached round {0}" } },
        { "online.playerDefault", new[] { "Jugador", "Jugador", "Player" } },
        { "online.full", new[] { "La sala está llena (máximo 20 jugadores).", "La sala està plena (màxim 20 jugadors).", "The room is full (maximum 20 players)." } },
        { "online.closing", new[] { "La sala anterior aún se está cerrando. Espera unos segundos y vuelve a intentarlo.", "La sala anterior encara s'està tancant. Espera uns segons i torna a provar.", "The previous room is still closing. Wait a few seconds and try again." } },
        { "online.portBusy", new[] { "No se pudo abrir el puerto UDP {0}. Comprueba que no haya otra sala abierta en este equipo y que el cortafuegos lo permita.", "No s'ha pogut obrir el port UDP {0}. Comprova que no hi haja una altra sala oberta en este equip i que el tallafocs el permeta.", "Could not open UDP port {0}. Check that no other room is open on this device and that the firewall allows it." } },
        { "online.createFail", new[] { "No se pudo crear la sala LAN: {0}", "No s'ha pogut crear la sala LAN: {0}", "Could not create the LAN room: {0}" } },
        { "online.badCode", new[] { "Escribe el código de la sala que te ha pasado el anfitrión.", "Escriu el codi de la sala que t'ha passat l'amfitrió.", "Enter the room code the host gave you." } },
        { "online.badCodeLan", new[] { "Escribe el código de 7 caracteres o la IP del anfitrión (ej. 192.168.1.42).", "Escriu el codi de 7 caràcters o la IP de l'amfitrió (p. ex. 192.168.1.42).", "Enter the 7-character code or the host IP (e.g. 192.168.1.42)." } },
        { "online.startFail", new[] { "No se pudo iniciar la conexión LAN.", "No s'ha pogut iniciar la connexió LAN.", "Could not start the LAN connection." } },
        { "online.joinFail", new[] { "No se pudo entrar en la sala: {0}", "No s'ha pogut entrar a la sala: {0}", "Could not join the room: {0}" } },
        { "online.timeoutConnect", new[] { "No se pudo conectar. Comprueba el código o IP, que el anfitrión haya creado la sala y que ambos estén en la misma red. Permite UDP {0} en el cortafuegos.", "No s'ha pogut connectar. Comprova el codi o IP, que l'amfitrió haja creat la sala i que tots dos estigueu a la mateixa xarxa. Permet UDP {0} al tallafocs.", "Could not connect. Check the code or IP, that the host created the room and that both devices are on the same network. Allow UDP {0} through the firewall." } },
        { "online.transportHost", new[] { "No se pudo abrir la sala LAN. Comprueba que el puerto UDP {0} esté libre y permitido en el cortafuegos.", "No s'ha pogut obrir la sala LAN. Comprova que el port UDP {0} estiga lliure i permés al tallafocs.", "Could not open the LAN room. Check that UDP port {0} is free and allowed through the firewall." } },
        { "online.transportClient", new[] { "No se pudo conectar con el anfitrión. Comprueba la IP y el puerto UDP {0}.", "No s'ha pogut connectar amb l'amfitrió. Comprova la IP i el port UDP {0}.", "Could not connect to the host. Check the IP and UDP port {0}." } },
        { "online.hostClosed", new[] { "Se cerró la conexión del anfitrión.", "S'ha tancat la connexió de l'amfitrió.", "The host connection closed." } },
        { "online.lost", new[] { "Se perdió la conexión con el anfitrión.", "S'ha perdut la connexió amb l'amfitrió.", "The connection to the host was lost." } },
        { "online.joinCheck", new[] { "No se pudo entrar en la sala. Comprueba el código o IP y que el anfitrión tenga la sala abierta en la misma red.", "No s'ha pogut entrar a la sala. Comprova el codi o IP i que l'amfitrió tinga la sala oberta a la mateixa xarxa.", "Could not join the room. Check the code or IP and that the host has the room open on the same network." } },
        { "online.missing", new[] { "Esta compilación no incluye el modo online. Usa una versión actualizada del juego (ver README.md).", "Esta compilació no inclou el mode en línia. Utilitza una versió actualitzada del joc (consulta README.md).", "This build does not include online mode. Use an updated version of the game (see README.md)." } },
        { "online.relayCreateFail", new[] { "No se pudo crear la sala online ({0}). Comprueba tu conexión a Internet.", "No s'ha pogut crear la sala en línia ({0}). Comprova la connexió a Internet.", "Could not create the online room ({0}). Check your Internet connection." } },
        { "online.relayJoinFail", new[] { "No se pudo entrar en la sala ({0}). Comprueba el código y tu conexión a Internet.", "No s'ha pogut entrar a la sala ({0}). Comprova el codi i la connexió a Internet.", "Could not join the room ({0}). Check the code and your Internet connection." } },
        { "online.relayTimeout", new[] { "No se pudo conectar con la sala. Comprueba el código y que el anfitrión siga con la sala abierta.", "No s'ha pogut connectar amb la sala. Comprova el codi i que l'amfitrió continue amb la sala oberta.", "Could not connect to the room. Check the code and that the host still has the room open." } },
        { "online.relayNoHost", new[] { "el servidor de Relay no respondió a tiempo", "el servidor de Relay no ha respost a temps", "the Relay server did not respond in time" } },
        { "settings.title", new[] { "Ajustes", "Configuració", "Settings" } },
        { "settings.audio", new[] { "SONIDO", "SO", "SOUND" } },
        { "settings.master", new[] { "Volumen general", "Volum general", "Master volume" } },
        { "settings.music", new[] { "Música", "Música", "Music" } },
        { "settings.effects", new[] { "Efectos", "Efectes", "Sound effects" } },
        { "settings.language", new[] { "Idioma", "Idioma", "Language" } },
        { "settings.resolution", new[] { "Resolución", "Resolució", "Resolution" } },
        { "settings.native", new[] { "Nativa", "Nativa", "Native" } },
        { "settings.fullscreen", new[] { "Pantalla completa", "Pantalla completa", "Fullscreen" } },
        { "settings.scale", new[] { "Escala de resolución", "Escala de resolució", "Resolution scale" } },
        { "settings.scaleHint", new[] { "Reduce la escala para ahorrar batería", "Redueix l'escala per a estalviar bateria", "Lower the scale to save battery" } },
        { "settings.reset", new[] { "Restablecer", "Restablir", "Reset" } },
        { "settings.done", new[] { "Volver", "Tornar", "Back" } },
    };

    static readonly string[] mundosVa = { "Primavera", "Estiu", "Tardor", "Hivern", "Extra" };
    static readonly string[] mundosEn = { "Spring", "Summer", "Autumn", "Winter", "Extra" };
    static readonly string[] abreviaturasEs = { "Pri", "Ver", "Oto", "Inv", "Ext" };
    static readonly string[] abreviaturasVa = { "Pri", "Est", "Tar", "Hiv", "Ext" };
    static readonly string[] abreviaturasEn = { "Spr", "Sum", "Aut", "Win", "Ext" };
    static readonly string[] descripcionesVa = {
        "Mulla la terra i fes créixer el blat", "Terra àrida: necessita aigua de dos poals diferents", "Pedres mur: tallen el pas de l'aigua",
        "L'aigua es congela: els poals no es poden recollir", "Terra àrida, murs i poals congelats: tot alhora" };
    static readonly string[] descripcionesEn = {
        "Water the soil and grow wheat", "Dry soil needs water from two different buckets", "Stone walls block the flow of water",
        "Water freezes: buckets cannot be picked up", "Dry soil, walls and frozen buckets: all at once" };

    static readonly string[] nivelesVa = {
        "Primer reg", "Mur de pedra", "Passadissos", "Terrasses", "El congost", "Camp partit", "Una sola forma", "Pedregar", "La trampa del centre", "Bancals",
        "Esquerdes", "Les muralles", "Precisió", "La plana", "Gran altiplà", "Grans camps", "Laberint de pedra", "El gran pedregar", "Camps llunyans", "La collita final",
        "Un poal no és suficient", "Doble reg", "Encreuament de bassals", "Davall del sol", "Sòl esquerdat", "La séquia", "Oasi", "Ombres del migdia", "Camps assedegats", "Gira-sols al sol",
        "Calor de juliol", "Humitat a l'hort", "Terra abrasadora", "El gran secà", "Sol de migdia", "L'última gota", "Onades de calor", "Collita daurada", "El pou llunyà", "Migdiada davall del sol",
        "Fulles caigudes", "El primer mur", "Tàpies", "Senders de tardor", "El clos", "Murs encreuats", "Bosc de pedra", "La verema", "Boira d'octubre", "La gran carabassa",
        "Fulles al vent", "Camí de fulles", "La tàpia llarga", "Camps de castanyes", "Racons de tardor", "El vell clos", "Sender de bolets", "La collita tardana", "Portes de pedra", "L'última tardor",
        "Primera gebrada", "Bassals de gel", "Petjades a la neu", "Riu gelat", "Cristalls", "Camí de gebrada", "Llac congelat", "Tempesta de neu", "Neu profunda", "L'últim floc",
        "Davall de zero", "Miralls de gel", "Camí de caramells", "Gel blau", "La nit gelada", "Cristalls del bosc", "Tempesta blanca", "El llac secret", "Cim nevat", "El cor de l'hivern",
        "Totes les estacions", "Esquerdes i gebrada", "Murs de gel", "L'encreuament gelat", "La gran sequera", "Laberint de gebrada", "Entre gel i pedra", "Tempesta dels quatre vents", "L'últim llindar", "La collita impossible" };

    static readonly string[] nivelesEn = {
        "First watering", "Stone wall", "Passages", "Terraces", "The gorge", "Split field", "Only one way", "Rocky ground", "The centre trap", "Raised beds",
        "Cracks", "The ramparts", "Precision", "The plain", "Great plateau", "Wide fields", "Stone maze", "The great rocky ground", "Distant fields", "The final harvest",
        "One bucket is not enough", "Double watering", "Crossing puddles", "Under the sun", "Cracked soil", "The irrigation ditch", "Oasis", "Midday shadows", "Thirsty fields", "Sunflowers in the sun",
        "July heat", "Moisture in the garden", "Scorching soil", "The great dryland", "Midday sun", "The last drop", "Heat waves", "Golden harvest", "The distant well", "Siesta under the sun",
        "Fallen leaves", "The first wall", "Stone fences", "Autumn paths", "The enclosure", "Crossed walls", "Stone forest", "The grape harvest", "October mist", "The great pumpkin",
        "Leaves in the wind", "Leafy path", "The long fence", "Chestnut fields", "Autumn corners", "The old enclosure", "Mushroom trail", "The late harvest", "Stone gates", "The last autumn",
        "First frost", "Icy puddles", "Tracks in the snow", "Frozen river", "Crystals", "Frosty path", "Frozen lake", "Blizzard", "Deep snow", "The last snowflake",
        "Below zero", "Ice mirrors", "Icicle path", "Blue ice", "The frozen night", "Forest crystals", "White blizzard", "The secret lake", "Snowy summit", "The heart of winter",
        "All seasons", "Cracks and frost", "Ice walls", "The frozen crossing", "The great drought", "Frost maze", "Between ice and stone", "Four winds storm", "The last threshold", "The impossible harvest" };

    public static string T(string clave, params object[] valores)
    {
        string[] opciones;
        if (!textos.TryGetValue(clave, out opciones)) return "[" + clave + "]";
        string texto = opciones[(int)Ajustes.Idioma];
        return valores.Length == 0 ? texto : string.Format(CultureInfo.InvariantCulture, texto, valores);
    }

    public static string En(Idioma idioma, string clave, params object[] valores)
    {
        string[] opciones;
        if (!textos.TryGetValue(clave, out opciones)) return "[" + clave + "]";
        return valores.Length == 0 ? opciones[(int)idioma] : string.Format(CultureInfo.InvariantCulture, opciones[(int)idioma], valores);
    }

    public static string Mundo(int mundo)
    {
        if (mundo < 0 || mundo >= Levels.Mundos.Length) return "";
        return Ajustes.Idioma == Idioma.Espanol ? Levels.Mundos[mundo].nombre : (Ajustes.Idioma == Idioma.Valenciano ? mundosVa[mundo] : mundosEn[mundo]);
    }

    public static string DescripcionMundo(int mundo)
    {
        if (mundo < 0 || mundo >= Levels.Mundos.Length) return "";
        return Ajustes.Idioma == Idioma.Espanol ? Levels.Mundos[mundo].descripcion : (Ajustes.Idioma == Idioma.Valenciano ? descripcionesVa[mundo] : descripcionesEn[mundo]);
    }

    public static string Abreviatura(int mundo)
    {
        if (mundo < 0 || mundo >= Levels.Mundos.Length) return "";
        return (Ajustes.Idioma == Idioma.Espanol ? abreviaturasEs : (Ajustes.Idioma == Idioma.Valenciano ? abreviaturasVa : abreviaturasEn))[mundo];
    }

    public static string Nivel(int nivel)
    {
        if (nivel < 0 || nivel >= Levels.Todos.Length) return "";
        return Ajustes.Idioma == Idioma.Espanol ? Levels.Todos[nivel].nombre : (Ajustes.Idioma == Idioma.Valenciano ? nivelesVa[nivel] : nivelesEn[nivel]);
    }

    public static string Posicion(int posicion)
    {
        if (Ajustes.Idioma == Idioma.Valenciano) return posicion + (posicion == 1 || posicion == 3 ? "r" : (posicion == 2 ? "n" : "t"));
        if (Ajustes.Idioma == Idioma.Ingles) return posicion + (posicion == 1 ? "st" : (posicion == 2 ? "nd" : (posicion == 3 ? "rd" : "th")));
        return posicion + "º";
    }

    public static string Numero(float valor)
    {
        string numero = valor.ToString("0.0", CultureInfo.InvariantCulture);
        return Ajustes.Idioma == Idioma.Ingles ? numero : numero.Replace('.', ',');
    }

    public static bool Completo()
    {
        foreach (var entrada in textos)
            if (entrada.Value.Length != 3 || string.IsNullOrEmpty(entrada.Value[0]) || string.IsNullOrEmpty(entrada.Value[1]) || string.IsNullOrEmpty(entrada.Value[2])) return false;
        if (nivelesVa.Length != Levels.Todos.Length || nivelesEn.Length != Levels.Todos.Length || mundosVa.Length != Levels.Mundos.Length || mundosEn.Length != Levels.Mundos.Length ||
            descripcionesVa.Length != Levels.Mundos.Length || descripcionesEn.Length != Levels.Mundos.Length || abreviaturasVa.Length != Levels.Mundos.Length || abreviaturasEn.Length != Levels.Mundos.Length) return false;
        foreach (string nombre in nivelesVa) if (string.IsNullOrEmpty(nombre)) return false;
        foreach (string nombre in nivelesEn) if (string.IsNullOrEmpty(nombre)) return false;
        return true;
    }
}
