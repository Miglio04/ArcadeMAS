# Architettura di ArcadeMAS

Questo documento descrive il percorso principale del progetto, concentrandosi su agenti, artefatti, interazione umana tramite voce e ChatBDI. Il movimento topologico e l'esplorazione degli edifici non sono trattati qui.

```text
Utente / AppVoiceExperience
  -> VRGazeInteraction
  -> ChatBdiConversationScript
  -> ChatBDI via WebSocket

Avatar e artefatti Unity (server)
  -> WebSocketChannel
  -> client WebSocket JaCaMo
  -> agenti ASL, azioni e artefatti Java
  -> messaggi di ritorno verso Unity
```

I percorsi dei file Unity sono relativi a `env/Assets/JaCa-Unity/`, quelli JaCaMo a `mind/src/`, salvo quando il percorso è scritto per intero.

## Legenda

- `<|--`: ereditarietà; la punta indica la superclasse
- `-->`: chiamata o utilizzo diretto
- `-.->` (`-->>` nei diagrammi di sequenza): collegamento tramite protocollo o callback

## 1. Attori e collegamenti principali

```mermaid
flowchart LR
    HUMAN["VRGazeInteraction"] -->|call, updateText, sendToBDI| CONV["ChatBdiConversationScript"]
    VOICE["AppVoiceExperience"] -->|trascrizioni vocali| HUMAN
    CONV -->|SendMessageToServer| CHAT_CONNECTOR["chatBdiConnetor"]
    CHAT_CONNECTOR -.->|WebSocket porta 8080| CHATBDI["ChatBDI / Interpreter"]
    CHATBDI -.->|chatResponse| CHAT_CONNECTOR
    CHAT_CONNECTOR -->|updateTextFromBDI| CONV

    AGENTS["AgentAvatar e sottoclassi"] -.->|WebSocket per agente| JACAMO["JaCaMo / VesnaAgent"]
    ARTS["Artifact e sottoclassi"] -.->|WebSocket per artefatto| CARTAGO["JaCaMo / artefatti CArtAgO"]
    JACAMO -.->|walk, stop, say, grab, release| AGENTS
    CARTAGO -.->|artifactAction| ARTS
    JACAMO -->|operazioni e proprietà osservabili| CARTAGO
```

`ChatBdiConversationScript` è separato dalla gerarchia `AgentAvatar`: gestisce la conversazione vocale con ChatBDI, mentre `AgentAvatar` gestisce il corpo degli agenti JaCaMo. I due componenti possono stare sullo stesso avatar.

## 2. Gerarchia C# e chiamate

```mermaid
classDiagram
    class PlayerAvatarScript
    class AgentAvatarSocial
    class AgentAvatarWithEyesAndVoice
    class AgentAvatar
    class AbstractMasElement
    class AbstractArtifact
    class Artifact

    AgentAvatarSocial <|-- PlayerAvatarScript
    AgentAvatarWithEyesAndVoice <|-- AgentAvatarSocial
    AgentAvatar <|-- AgentAvatarWithEyesAndVoice
    AbstractMasElement <|-- AgentAvatar
    AbstractMasElement <|-- AbstractArtifact
    AbstractArtifact <|-- Artifact

    class MovementModel
    class WaypointMovement
    class TopologicalMovement
    class AgentBeliefs
    class PlayerBeliefs

    MovementModel <|-- WaypointMovement
    MovementModel <|-- TopologicalMovement
    AgentBeliefs <|-- PlayerBeliefs
```

Le chiamate esterne alla gerarchia sono mostrate separatamente:

```mermaid
flowchart LR
    player["PlayerAvatarScript"] -->|handleUserInteraction| util["UnityJacamoIntegrationUtil"]
    player -->|Awake assegna Waypoints| walking["WaypointMovement"]
    player -->|AgentBeliefs| beliefs["PlayerBeliefs"]

    social["AgentAvatarSocial"] -->|GetComponent| movement["MovementModel"]
    social -->|GetComponentInChildren| animation["AvatarAnimationController"]
    social -->|Enqueue| dispatcher["UnityMainThreadDispatcher"]

    avatar["AgentAvatar"] -->|SendMessageToJaCaMoBrain| channel["WebSocketChannel"]
    element["AbstractMasElement"] -->|new| info["WSConnectionInfoModel"]
    element -->|new, StartServer| channel
```

### File e funzioni della gerarchia

| File | Funzioni o relazioni rilevanti |
|---|---|
| `Core/AbstractMasElement.cs` | `initializeWebSocketConnection()`, `startServer()` |
| `Avatars/Agents/AgentAvatar.cs` | `Awake()`, `SendMessageToJaCaMoBrain()`, `OnMessage()`, `HandleArtifactGrab()`, `HandleArtifactRelease()` |
| `Avatars/Agents/AgentAvatarWithEyesAndVoice.cs` | `Awake()`, `initializeAvatarWithEyes()`, `SetBaloonText()`, `EnableDisableVisionCone()`, `OnMessage()` |
| `Avatars/Agents/AgentAvatarSocial.cs` | `Awake()`, `OnMessage()`, `HandleWalkMessage()`, `HandleAgentStop()`, `HandleAgentRotate()`, `HandleAgentSay()`, `HandleAgentGrab()`, `HandleAgentRelease()` |
| `Examples/Arcade/Scripts/PlayerAvatarScript.cs` | `Awake()`, `handleUserInteraction()`, proprietà `AgentBeliefs` |
| `Avatars/MovementModels/MovementModel.cs` | contratto astratto `StartWalking()` e `HandleWalkMessage()`; `ReachDestination()`, `RotateTowardsTarget()`, `StopAgent()` |
| `Avatars/MovementModels/WaypointMovement.cs` | `HandleWalkMessage()`, `HandleTargetedWalk()`, `HandleRandomWalk()`, `WalkRoutine()` |
| `Avatars/MovementModels/TopologicalMovement.cs` | `HandleWalkMessage()`, `GoToNode()`, `GoToPosition()` |
| `Core/model/AgentBeliefs.cs` | `GetBeliefsAsLiterals()`; produce `friends`, `neutrals`, `personality` |
| `Examples/Arcade/Scripts/PlayerBeliefs.cs` | aggiunge `budget`, `tokens`, `token_price` |
| `Core/Types/GoalTypes.cs`, `Examples/Arcade/Scripts/ArcadeGoalTypes.cs` | goal selezionabili nell'Inspector e trasformati in goal ASL |
| `Avatars/AvatarAnimationController.cs` | `SetAnimationState()`, `SetSpeed()` |

## 3. Avvio dell'applicazione

```mermaid
sequenceDiagram
    participant U0 as Unity runtime
    participant E as Avatar e artefatti
    participant H as chatBdiConnetor
    participant R as RunJacamo
    participant U as UnityJacamoIntegrationUtil
    participant C as ChatBDIConfigurator
    participant F as File .jcm
    participant J as JaCaMo
    participant B as ChatBDI / Interpreter

    U0->>E: Awake()
    E->>E: initializeWebSocketConnection()
    U0->>H: Start()
    H->>H: server WebSocket sulla porta 8080
    U0->>R: Start()
    R->>R: trova i tag JacamoAgent e Artifact
    R->>U: ConfigureJcmFile(avatars, artifacts, chatBDI)
    U->>E: legge AgentType, port, Goals, AgentBeliefs
    opt chatBDI attivo in RunJacamo
        U->>C: JcmUserAgentConfiguration
        C-->>U: definizione dell'agente user
    end
    U->>F: scrive agenti, workspace e asl-path
    U->>F: WriteCurrentJcm() scrive mind/current-jcm.txt
    R->>U: StartWebSocketConnections()
    U->>E: startServer(), se non è già attivo
    R->>U: RunJaCaMoApp()
    U-->>R: ritorna subito
    Note over J: avviato a mano con ./gradlew run
    J->>F: legge il .jcm dell'ultima scena giocata
    J-->>E: ogni agente e artefatto si collega al suo server
    opt agente user presente nel .jcm
        J->>B: init()
        B-->>H: ChatBdiWebSocketClient si collega alla porta 8080
    end
```

Punti da ricordare:

1. Unity è sempre il **server**, JaCaMo il **client**: si preme Play prima e si avvia JaCaMo dopo.
2. `RunJaCaMoApp()` contiene un `return` immediato, quindi JaCaMo va avviato a mano dalla cartella `mind` con `./gradlew run`. Senza `-Pjcm` parte il file indicato in `mind/current-jcm.txt`, cioè quello dell'ultima scena giocata.
3. Il file `.jcm` da scrivere è il campo `jcmFilePath` dell'`envManager`; se è vuoto si usa `mind/<nome scena>.jcm`.
4. La porta di un avatar si imposta nell'Inspector; quella di un artefatto la assegna `PortAssigner` a ogni Play.
5. Per ogni avatar Unity sceglie il file ASL dal tipo di agente e dal modello di movimento, per esempio `generatedFiles/directPlayer.asl` (sezione 9).

Configurazione ChatBDI durante l'avvio, solo se il campo `chatBDI` di `RunJacamo` è attivo:

1. `ConfigureJcmFile()` cerca `ChatBDIConfigurator` nella scena.
2. `ChatBDIConfigurator.JcmUserAgentConfiguration` genera la definizione dell'agente `user` con architettura `jacaunity.chatbdi.Interpreter`, con i provider, i modelli, gli endpoint e i percorsi dei prompt. La chiave API impostata nell'Inspector finisce nel `.jcm`.
3. Quando JaCaMo crea l'agente `user`, `Interpreter.init()` crea `ChatBdiWebSocketClient`, che si collega al server Unity. La porta `8080` è fissa nel codice Java.

File coinvolti:

- `Core/RunJaCaMo.cs` (classe `RunJacamo`)
  - `Start()` trova avatar e artefatti e coordina l'avvio.
- `Core/util/UnityJacamoIntegrationUtil.cs`
  - `ConfigureJcmFile()` genera agenti e workspace.
  - `GenerateAgentsContent()` itera gli avatar; `BuildAgentDefinition()` scrive il singolo agente.
  - `ResolveAgentAslFile()` sceglie o crea il file ASL dell'agente.
  - `ConfigureEnvironmentArtifacts()` genera gli artefatti JaCaMo.
  - `StartWebSocketConnections()` chiama `startServer()` su avatar e artefatti.
- `Core/util/ChatBDI/ChatBDIConfigurator.cs`
  - proprietà `JcmUserAgentConfiguration` per l'agente `user`.
- `Environment/PortAssigner.cs`
  - porte degli artefatti.
- `mind/src/env/examples/arcade/arcade.jcm`
  - configurazione JaCaMo della scena `GamingRoom`, riscritta da Unity a ogni Play.

## 4. Flusso di interazione del player verso JaCaMo

```mermaid
sequenceDiagram
    participant XR as XR SelectEntered
    participant P as PlayerAvatarScript
    participant U as UnityJacamoIntegrationUtil
    participant W as WebSocketChannel
    participant C as WsClient
    participant V as VesnaAgent

    XR->>P: handleUserInteraction()
    P->>U: CreateAndConvertJacamoMessageIntoJsonString("userInteraction", ...)
    U->>U: new InteractionData("user")
    U->>U: new BrainMessage("body", "player", "user_interaction", data)
    U-->>P: JSON
    P->>W: SendMessageToJaCaMoBrain(json)
    W-->>C: messaggio WebSocket
    C->>V: handle_msg()
    V->>V: vesna_handle_msg()
    V->>V: handle_user_interaction()
    V->>V: aggiunge la belief user_interaction
```

La belief `user_interaction` arriva all'agente, ma al momento nessun piano ASL reagisce: un agente che deve rispondere alla selezione dell'utente aggiunge un piano `+user_interaction`.

Nella scena `GamingRoom` lo stesso evento `SelectEntered` del player chiama anche `VRGazeInteraction.ToggleConversation()`, che apre la conversazione vocale (sezione 7).

File e funzioni:

- `Examples/Arcade/Scripts/PlayerAvatarScript.cs`: `handleUserInteraction()`
- `Core/util/UnityJacamoIntegrationUtil.cs`: `CreateAndConvertJacamoMessageIntoJsonString()`
- `Core/model/io/InteractionData.cs`, `Core/model/io/BrainMessage.cs`
- `Avatars/Agents/AgentAvatar.cs`: `SendMessageToJaCaMoBrain()`
- `Core/WebSocketChannel.cs`: `sendMessage()`
- `jacaunity/vesna/WsClient.java`: `onMessage()`
- `jacaunity/vesna/VesnaAgent.java`: `vesna_handle_msg()`, `handle_user_interaction()`

## 5. Server WebSocket Unity e client JaCaMo

```mermaid
flowchart LR
    subgraph Unity["Unity / env"]
        AA["AgentAvatar.Awake()"] --> IW["AbstractMasElement.initializeWebSocketConnection()"]
        IW --> INFO["WSConnectionInfoModel"]
        IW --> CHANNEL["WebSocketChannel"]
        CHANNEL --> SERVER["WebSocketServer<br/>porta dell'avatar"]
        SEND["AgentAvatar.SendMessageToJaCaMoBrain()"] --> CHANNEL
        SERVER --> BEHAVIOR["CustomWebSocketBehavior.OnMessage()"]
        BEHAVIOR --> ONMSG["OnMessage() dell'avatar"]
    end

    subgraph Mind["JaCaMo / mind"]
        CLIENT["WsClient"] --> HANDLER["WsClientMsgHandler"]
        HANDLER --> VESNA["VesnaAgent"]
        VESNA -->|segnali e belief| PLANS["piani ASL dell'agente"]
        PLANS --> ACTION["azioni interne jacaunity.vesna"]
        ACTION -->|perform| VESNA
        VESNA --> CLIENT
    end

    SERVER -.->|WebSocket| CLIENT
    CLIENT -.->|WebSocket| SERVER
```

Tra corpo e mente di un agente viaggia sempre un JSON `{sender, receiver, type, data}`. In Unity è `BrainMessage` in uscita e `WsMessage` in entrata.

Messaggi dal corpo alla mente, smistati da `VesnaAgent.vesna_handle_msg()`:

| `type` | Effetto sull'agente |
|---|---|
| `sight` | segnale `seen(Tipo, Modello, Nome)`, inviato dal cono visivo |
| `movement` | segnale `reached(Tipo, Destinazione)`, con tipo `place` o `friend` |
| `user_interaction` | belief `user_interaction` |
| `current_room` | belief `current_room(Stanza)`, usata dal movimento topologico |
| `node`, `edge`, `connector_link`, `door_dist`, `new_object`, `corridor`, `exploration_complete` | belief con lo stesso nome, inviate durante l'esplorazione |

`VesnaAgent` sa leggere anche `signal`, `door` e `artifactStrategy`, che al momento Unity non invia agli agenti.

File Unity:

- `Core/WebSocketChannel.cs`
  - `StartServer()`, `StopServer()`, `sendMessage()` e la classe interna `CustomWebSocketBehavior`.
- `Core/model/WSConnectionInfoModel.cs`
  - `getUrl()`, `getName()`.
- `Core/AbstractMasElement.cs`
  - crea il server per ogni avatar o artefatto.
- `Avatars/Agents/AgentAvatar.cs`
  - invia messaggi con `SendMessageToJaCaMoBrain()`.
- `Avatars/Agents/AgentAvatarSocial.cs`
  - riceve e gestisce i comandi della sezione 6.

File Java:

- `jacaunity/vesna/VesnaAgent.java`
  - `loadInitialAS()` legge le belief `address` e `port`, crea `WsClient` e si collega.
  - `perform()` invia i comandi al corpo Unity.
  - `vesna_handle_msg()` interpreta i messaggi ricevuti.
- `jacaunity/vesna/WsClient.java`
  - `onMessage()` e `onError()` inoltrano messaggi ed errori a `WsClientMsgHandler`.
- `jacaunity/vesna/WsClientMsgHandler.java`
  - callback `handle_msg()` e `handle_error()`.

## 6. Comandi ricevuti dal corpo dell'agente

```mermaid
flowchart TD
    JAVA["walk, stop, says, grab, release"]
    PERFORM["VesnaAgent.perform()"]
    SERVER["CustomWebSocketBehavior"]
    SOCIAL["AgentAvatarSocial.OnMessage()"]
    DISPATCH["UnityMainThreadDispatcher"]
    MOVE["MovementModel.HandleWalkMessage()"]
    STOP["MovementModel.StopAgent()"]
    SAY["HandleSpeechBalloon()"]
    GRAB["HandleArtifactGrab()"]
    RELEASE["HandleArtifactRelease()"]

    JAVA --> PERFORM
    PERFORM -.->|WebSocket| SERVER
    SERVER --> SOCIAL
    SOCIAL --> DISPATCH
    DISPATCH --> MOVE
    DISPATCH --> STOP
    DISPATCH --> SAY
    DISPATCH --> GRAB
    DISPATCH --> RELEASE
```

Ogni azione è una classe in `jacaunity/vesna/` che costruisce il JSON nel metodo `execute()`:

| Azione Java | `type` | Dati Unity | Gestore in `AgentAvatarSocial` |
|---|---|---|---|
| `walk.java` | `walk` | `WalkData` | `HandleWalkMessage()`, che passa il messaggio al `MovementModel` |
| `stop.java` | `stop` | nessuno | `HandleAgentStop()` |
| `says.java` | `say` | `SaysData` | `HandleAgentSay()` |
| `grab.java` | `grab` | `GrabData` | `HandleAgentGrab()` |
| `release.java` | `release` | `ReleaseData` | `HandleAgentRelease()` |
| `rotate.java` | `rotate` | `RotateData` | `HandleAgentRotate()` |

`rotate` e `jump` costruiscono il comando ma non chiamano `perform()`: al momento non arrivano a Unity.

Se la destinazione di `walk` è un artefatto con una coda (`QueueSocket`), l'avatar si ferma su un posto libero o in fondo alla fila; altrimenti raggiunge il suo `AnchorPoint`.

I modelli JSON sono in `Core/model/io/`, i valori di `type` in `Core/Types/MessageTypes.cs`, il passaggio al thread principale in `Core/util/UnityMainThreadDispatcher.cs`.

## 7. Conversazione vocale: Human, AppVoiceExperience e ChatBDI

Questo ramo è parallelo al messaggio `user_interaction` della sezione 4.

```mermaid
sequenceDiagram
    participant XR as XR SelectEntered
    participant G as VRGazeInteraction
    participant V as AppVoiceExperience
    participant A as ChatBdiConversationScript
    participant C as chatBdiConnetor
    participant WS as WebSocketChannel
    participant BWS as ChatBdiWebSocketClient
    participant BDI as ChatBDI / Interpreter

    XR->>G: ToggleConversation()
    G->>A: call()
    G->>V: Activate()
    V-->>G: OnPartialTranscription(text)
    G->>A: updateText(text)
    V-->>G: OnFullTranscription(text)
    G->>A: sendToBDI()
    G->>V: Deactivate()
    A->>C: SendMessageToServer()
    C->>WS: sendMessage()
    WS-->>BWS: chatMessage
    BWS->>BDI: handleUserMsg()
    BDI->>BWS: onAgentResponse()
    BWS-->>WS: chatResponse
    WS->>C: OnWebSocketMessage()
    C->>A: updateTextFromBDI()
```

Il ciclo della voce è questo:

1. `VRGazeInteraction.ToggleConversation()` seleziona l'agente e chiama `ChatBdiConversationScript.call()`; una seconda selezione dello stesso agente chiude la conversazione.
2. `ActivateAgent()` attiva `AppVoiceExperience`.
3. Gli eventi `OnPartialTranscription` e `OnFullTranscription` richiamano `OnTranscriptionDetected()` e `OnFullTranscriptionDetected()`.
4. La trascrizione completa viene inviata con `sendToBDI()` nella forma `@agente messaggio`, poi il microfono si ferma. Le parole di chiusura (`goodbye`, `bye`…) terminano la conversazione, quelle di annullamento (`cancel`, `stop`…) chiamano `CancelText()`.
5. `ChatBdiWebSocketClient` legge i destinatari `@agente` e passa il testo a `Interpreter.handleUserMsg()`, che lo traduce per gli agenti.
6. La risposta `chatResponse` torna a Unity e `updateTextFromBDI()` aggiorna il testo sopra l'agente.

File Unity:

- `Human/HumanScript.cs` (classe `VRGazeInteraction`)
  - `ToggleConversation()`, `ActivateAgent()`, `DeactivateAgent()`, `OnTranscriptionDetected()`, `OnFullTranscriptionDetected()`.
- `Avatars/Conversations/ChatBdiConversationScript.cs`
  - `call()`, `endCall()`, `updateText()`, `sendToBDI()`, `updateTextFromBDI()`, `CancelText()`. Il destinatario è `receiverTag` o, se vuoto, il nome del GameObject.
- `Core/util/ChatBDI/chatBdiConnetor.cs`
  - `Start()`, `Update()`, `OnWebSocketMessage()`, `SendMessageToServer()`.
- `Core/model/io/ArtifactMessage.cs`
  - modello dei messaggi `chatMessage` e `chatResponse`.
- `env/Assets/voiceApp.asset`
  - configurazione Wit.ai dell'esperienza vocale, assegnata a `VRGazeInteraction.appVoiceExperience`.

File Java:

- `jacaunity/chatbdi/Interpreter.java`
  - inizializza ChatBDI e traduce i messaggi tra linguaggio naturale e agenti.
- `jacaunity/chatbdi/ChatBdiWebSocketClient.java`
  - `start()` apre la connessione verso Unity e riprova finché non riesce.
  - `handleIncomingMessage()` legge `chatMessage`; `onAgentResponse()` invia `chatResponse`.
- `jacaunity/chatbdi/ChatBdiResponseListener.java`
  - contratto `onAgentResponse(agent, message)` per il ritorno della risposta.

## 8. Artefatti e workspace JaCaMo

`RunJacamo` non configura solo gli agenti: raccoglie tutti gli oggetti con tag `Artifact`, li dichiara nel workspace del `.jcm` e apre un server WebSocket per ciascuno.

```mermaid
flowchart LR
    subgraph BODY["Corpo: Unity"]
        RUN["RunJacamo.Start()"] --> UTIL["ConfigureEnvironmentArtifacts()"]
        UTIL --> JCM["workspace nel file .jcm"]
        ART["Artifact / sottoclassi C#"] --> INIT["initializeWebSocketConnection()"]
        INIT --> SERVER["WebSocketChannel"]
        SERVER --> ONMSG["Artifact.OnMessage()"]
        ONMSG --> HANDLER["HandleTriggeredEvent()"]
    end

    subgraph MIND["Mente: JaCaMo / CArtAgO"]
        DECL["dichiarazione dell'artefatto"] --> JAVA["classe Java dell'artefatto"]
        JAVA --> BASE["AbstractMasElementArtifact"]
        BASE --> CLIENT["WsClient"]
        OPS["piani ASL"] -->|operazioni| JAVA
        JAVA -->|proprietà e segnali| OPS
    end

    JCM --> DECL
    CLIENT -.->|WebSocket| SERVER
    SERVER -.->|WebSocket| CLIENT
```

### Mente e corpo dello stesso artefatto

Ogni artefatto ha due rappresentazioni collegate:

- il **corpo** è l'oggetto Unity, gestito da `Artifact.cs` o da una sottoclasse; mostra lo stato e reagisce agli eventi fisici o dell'interfaccia;
- la **mente** è l'artefatto CArtAgO in Java, che espone operazioni, proprietà osservabili e segnali per gli agenti, e prende le decisioni.

| Mente (Java) | Corpo (Unity) |
|---|---|
| `jacaunity/env/artifacts/EnvManagerArtifact.java` | `Artifacts/EnvironmentManagerArtifact.cs` |
| `jacaunity/env/artifacts/GrabbableArtifact.java` | `Artifacts/Base/Artifact.cs` con *Is Grabbable* attivo |
| `jacaunity/env/artifacts/SnapPointArtifact.java` | `Artifacts/SnapPointArtifact.cs` |
| `jacaunity/env/artifacts/DoorArtifact.java` | `Environment/DoorVarcoScript.cs` e `Artifacts/DoorVarcoArtifactBridge.cs` |
| `jacaunity/env/artifacts/GenericArtifact.java` | `Artifacts/Base/Artifact.cs`, quando il tipo non ha una classe Java propria |
| `env/examples/arcade/TokenMachineArtifact.java` | `Examples/Arcade/Scripts/TokenMachineScript.cs` |
| `env/examples/arcade/SinglePlayerGameArtifact.java` | `Examples/Arcade/Scripts/SinglePlayerGameScript.cs` |
| `env/examples/arcade/MultiPlayerGameArtifact.java` | `Examples/Arcade/Scripts/MultiPlayerGameScript.cs` |

Classi di base e di supporto:

- Java: `jacaunity/env/artifacts/base/AbstractMasElement.java`, `AbstractMasElementArtifact.java` e `SharedAccessArtifact.java` nella stessa cartella, `jacaunity/websocket/WsClient.java`, `jacaunity/model/WsMessage.java`, `jacaunity/utils/ObjectMapperUtils.java`.
- Unity: `Artifacts/Base/AbstractArtifact.cs`, `Artifacts/QueueSocket.cs`, `Avatars/Conversations/QueueFormation.cs`, `Core/model/io/ArtifactMessage.cs`, `Core/model/io/ArtsData.cs`.

### Flusso generale

1. `Artifact.Awake()` prende la porta da `PortAssigner`, crea il `WebSocketChannel` e avvia il server.
2. `ConfigureEnvironmentArtifacts()` usa `ArtifactType`, la porta e `ArtifactProperties` per scrivere le dichiarazioni nel workspace `.jcm`. Le proprietà, se presenti, sono il terzo argomento di `init`.
3. Quando JaCaMo istanzia l'artefatto Java, `AbstractMasElementArtifact.init()` crea il `WsClient` e attende il collegamento al corpo.
4. Un'operazione chiamata da un piano ASL può avvisare il corpo con `notifyUnityAction(azione, parametri)`. Unity riceve un messaggio `artifactAction` / `triggered` e lo passa a `HandleTriggeredEvent()`, dove `AgentEvent` è l'azione e `Param` contiene i parametri.
5. Un evento Unity invia un JSON alla mente; l'artefatto Java lo riceve in `onMessageReceived()`, aggiorna le proprietà osservabili e segnala gli agenti. I pulsanti dell'artefatto usano `SendActionToJacamo()`, che invia `{"type": "<azione>"}`.

Dalla mente al corpo il formato è `WsMessage.java` ↔ `ArtifactMessage.cs` (`messageType`, `messagePayload`, `agentEvent`, `agentName`, `param`). Dal corpo alla mente si usano `BrainMessage` o il JSON breve del punto 5. Chi cambia un campo lo cambia da entrambe le parti.

### Artefatti con posti limitati e coda

`SharedAccessArtifact` è la classe base degli artefatti usati da un numero limitato di agenti: ha N posti e una sola lista d'attesa, condivisa da agenti e utente VR. Cabinati e macchinetta dei token hanno 1 posto, il calcetto 4 e il biliardo 2.

```mermaid
sequenceDiagram
    participant A as Piani ASL
    participant S as SharedAccessArtifact
    participant Q as QueueSocket
    participant X as Utente VR

    A->>S: requestAccess(agente)
    X->>Q: entra nella zona della coda
    Q-->>S: joinQueue
    S->>S: assegna i posti liberi in ordine di arrivo
    S->>A: proprietà osservabile owners
    S->>A: segnale access_granted
    S-->>Q: queueChanged con owners e queue
    Q->>Q: dispone gli agenti e aggiorna l'etichetta
    X->>Q: esce dalla zona
    Q-->>S: leaveQueue
```

- `owners` contiene il proprietario di ogni posto, `""` se il posto è libero; l'utente VR compare come `user`.
- L'ordine lo decide sempre la mente. `QueueSocket` mostra la coda e `QueueFormation` manda gli agenti al loro posto.
- I pulsanti dell'utente funzionano solo quando ha un posto. Se l'utente non lo usa entro 20 secondi e qualcuno aspetta, il posto passa al prossimo; ai tavoli questo limite non c'è.
- Lato ASL basta il piano `!acquire_access(ArtifactId, Nome)` di `artifactPlans.asl`.
- `MultiPlayerGameArtifact` fa partire la partita quando tutti i posti sono occupati e la chiude per tutti insieme, con i segnali `match_started`, `match_ended` e `match_cancelled`.

### Altri esempi di comunicazione

- **Ricerca di artefatti.** `EnvManagerArtifact.retrieveAllArtifacts()`, `retrieveArtifactsByType()` e `retrieveNearestArtifactByType()` inviano `all_artifact`, `all_artifact_by_type` e `nearest`. `EnvironmentManagerArtifact` interroga gli oggetti Unity e risponde con un messaggio `arts_info`, che contiene `names` e, per la ricerca del più vicino, `RoomNodes`. La mente lo gira all'agente richiedente come segnale `artifact_names`. L'agente lo riceve solo se ha fatto `focus` sull'`envManager`.
- **Oggetti da prendere.** `GrabbableArtifact` chiede a Unity `is_grabbable` e riceve `grabbable_status`. Gli agenti usano `attemptGrab` e `attemptRelease`, che aggiornano `isAvailable` e `currentOwner`. La presa dell'utente VR arriva da Unity come `grabbed`.
- **Macchinetta e cabinati.** `TokenMachineArtifact` e `SinglePlayerGameArtifact` chiamano `notifyUnityAction()`; `TokenMachineScript` e `SinglePlayerGameScript` aggiornano gli schermi in `HandleTriggeredEvent()`.
- **Porta.** `DoorVarcoArtifactBridge` dovrebbe inviare `update_status` con `isOpen` e `isLocked`, e `DoorArtifact.tryOpen()` dovrebbe aprire la porta. Nel codice attuale i formati non coincidono: `update_status` non è previsto da `CreateAndConvertJacamoMessageIntoJsonString()` e parte come `error`, mentre il comando Java usa il campo `operation` e Unity legge `messagePayload`. Finché non vengono allineati, stato e comando non arrivano.

## 9. File ASL inclusi

```mermaid
flowchart TD
    JCM["env/examples/arcade/arcade.jcm"] --> GEN["agt/generatedFiles/directPlayer.asl<br/>scritto da Unity"]
    GEN --> PLAYER["agt/examples/arcade/player.asl"]
    GEN --> MOVE["libraryPlans/movementPlans/directMovement.asl"]
    PLAYER --> GENERIC["libraryAgents/genericAgent.asl"]
    PLAYER --> TEMPLATES["template JaCaMo: common-cartago, common-moise, org-obedient"]
    GENERIC --> ARTS["libraryPlans/artifactPlans.asl"]
    GENERIC --> COMM["libraryPlans/communicationPlans.asl"]
    GENERIC --> DET["libraryPlans/detectionPlans.asl"]
    GENERIC --> BASIC["libraryPlans/movementPlans/basicMovementPlans.asl"]
    BASIC -->|walk| VESNA["azioni jacaunity.vesna"]
    ARTS -->|grab, release| VESNA
```

- I percorsi degli include sono relativi alle cartelle dell'`asl-path` (`., src/agt, src/jacaunity/agt`), che Unity scrive in fondo a ogni `.jcm`.
- Unity crea i file in `mind/src/agt/generatedFiles/` quando mancano: il nome è `<movimento><Tipo>.asl`, con `topological` per gli avatar con `TopologicalMovement` e `direct` per gli altri. Non sono tracciati da git.
- L'explorer fa eccezione: usa direttamente `libraryAgents/explorer.asl`, che ha i propri piani di navigazione.
- Gli agenti che conversano includono `libraryAgents/conversationAgent.asl` al posto di `genericAgent.asl`: aggiunge `libraryPlans/conversationPlans/agentConversation.asl` e `conversation_data.asl`.
- Ogni file ASL della libreria inizia con un commento che ne spiega l'uso. Le cartelle degli esempi sono descritte in `mind/src/env/examples/README.md` e `env/Assets/JaCa-Unity/Examples/README.md`.
