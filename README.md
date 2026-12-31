# Giardino Giapponese Low Poly

![Ponte sullo stagno con ninfee, lanterne accese e muro in pietra](docs/01-ponte.jpg)

> 🇬🇧 **In short:** a low poly Japanese garden from the Edo period, explorable in first person. Cross the
> stone bridge, look around the dojo, pick up a katana and shuriken. Built with Unity 6 (URP) and C#,
> modeled in Blender, with fully original music and sound.

Attraversa il ponte in pietra, scopri il dojo tra i ciliegi in fiore, raccogli una katana: un giardino
giapponese del periodo Edo in stile low poly, da esplorare in prima persona.

Applicazione **desktop standalone per Windows**, sviluppata in **Unity 6.7** con Universal Render
Pipeline. Modellazione in Blender, texture in GIMP, musica in MuseScore Studio, suoni in Audacity.

Realizzato per il corso di **Sistemi di Realtà Virtuale**, Dipartimento di Informatica.

| Lanterna | Fiori di loto | Rocce e ciliegio |
|---|---|---|
| ![Lanterna accesa accanto al muro](docs/02-lanterna.jpg) | ![Fiori di loto e ninfee sullo stagno](docs/03-loto.jpg) | ![Lanterna tra i massi, sotto un ciliegio](docs/04-rocce.jpg) |

---

## Piattaforma

Esplorazione in prima persona con tastiera e mouse.

Il porting in **realtà virtuale** è previsto come evoluzione successiva. L'intero lavoro svolto — mesh,
UV, materiali, illuminazione e architettura del codice di interazione — è riutilizzabile in VR senza
rifacimenti: cambia solo chi guida la camera e chi invoca le interazioni. La scelta di URP come render
pipeline va in questa direzione, essendo anche quella consigliata per la VR.

---

## L'ambiente

Un giardino cintato con stagno centrale, attraversato da un ponte in pietra e affacciato su una
struttura in stile dojo.

| Elemento | Dettaglio |
|---|---|
| Terreno | Superficie modellata con avvallamento per lo stagno, 20 × 39 unità |
| Acqua | Piano d'acqua con guado percorribile |
| Ponte | Struttura in pietra con parapetto |
| Dojo | Edificio tradizionale con recinzione |
| Muro perimetrale | Cinta in pietra, 38 unità di sviluppo |
| Vegetazione | Ciliegi in fiore, ninfee, fiori di loto |
| Rocce | 8 massi distribuiti sul greto e lungo il perimetro |
| Illuminazione | Lanterne in pietra stile pagoda con luce emissiva |
| Armi | Katana e shuriken, raccoglibili |

---

## Comandi

| Tasto | Azione |
|---|---|
| **WASD** | Movimento |
| **Mouse** | Rotazione visuale |
| **Shift** | Corsa |
| **Spazio** | Salto |
| **E** | Interagisci — raccogli un'arma o apri la scheda di un oggetto |
| **G** | Lascia cadere l'oggetto in mano |
| **Esc** | Chiudi la scheda informativa |

Inquadrando un oggetto interagibile compare un prompt a schermo. Le armi vengono impugnate e seguono
la visuale; gli elementi architettonici aprono un pannello con nome e descrizione.

---

## Come aprire il progetto

Serve **Unity 6.7** (6000.7.1f1) o superiore.

```bash
git clone https://github.com/sirAlfry/Japanese-Garden.git
```

1. Aprire la cartella clonata da **Unity Hub**
2. Caricare la scena da `Assets/Scenes/SampleScene.unity`
3. Premere **Play**

Al primo avvio Unity ricostruisce la cartella `Library/`, che non è versionata: l'importazione può
richiedere qualche minuto.

### Impostazioni richieste

| Voce | Valore |
|---|---|
| `Project Settings > Player > Active Input Handling` | *Input System Package (New)* |
| `Project Settings > Player > Color Space` | Linear |
| `Project Settings > XR Plug-in Management` | Nessun provider attivo (build desktop) |

Il codice del controller è racchiuso in blocchi `#if ENABLE_INPUT_SYSTEM`: con l'Active Input Handling
sul vecchio Input Manager non viene compilato e il personaggio resta immobile.

---

## Architettura del codice

Sei script in `Assets/Scripts/`, costruiti attorno a un'unica interfaccia.

| File | Ruolo |
|---|---|
| `IInteractable.cs` | Interfaccia comune a tutto ciò con cui si può interagire: nome, descrizione, verbo del prompt, azione |
| `ObservableObject.cs` | Oggetti descrivibili (dojo, ponte, lanterna, albero) |
| `PickupItem.cs` | Oggetti raccoglibili (katana, shuriken): fisica, presa, rilascio |
| `PlayerInteractor.cs` | Raycast dalla camera, gestione del prompt e dell'oggetto in mano |
| `InteractionUI.cs` | Mirino, prompt e pannello informativo — costruisce il Canvas a runtime |
| `BoundaryWalls.cs` | Muri invisibili perimetrali generati dai bounds del terreno |

`PlayerInteractor` non conosce i tipi concreti: dialoga solo con `IInteractable`. Aggiungere un nuovo
tipo di oggetto interagibile significa scrivere una classe che implementa l'interfaccia, **senza
modificare una riga del codice del giocatore**.

Due scelte pensate per ridurre il lavoro manuale nell'editor:

- **`InteractionUI` genera il proprio Canvas a runtime** — mirino, prompt e pannello — se non ne trova
  uno già presente. Nessuna interfaccia da montare a mano
- **`BoundaryWalls` calcola il perimetro dai bounds reali del terreno**, senza coordinate inserite a
  mano. Se il terreno viene ridimensionato, i muri si adeguano al successivo avvio

Il personaggio è basato sugli **Starter Assets - FirstPerson (URP)** di Unity Technologies, di cui sono
state importate solo le cartelle `Prefabs`, `Scripts` e `InputSystem`.

---

## Note tecniche

### Riscrittura delle UV con box projection

Le texture apparivano "pettinate" in strisce su muro, ponte e albero. Misurando l'area UV di ogni
faccia è emerso che oltre metà erano **degeneri** — triangoli con area geometrica reale ma collassati
su una linea nello spazio UV, con conseguente spalmatura infinita della texture. Lo Smart UV Project di
Blender non risolveva il problema.

Le UV di tutti e 21 gli oggetti sono state ricalcolate con una **proiezione box world-space** scritta
in Python/bmesh: per ogni faccia si individua l'asse dominante della normale, si sceglie il piano di
proiezione corrispondente e si dividono le coordinate mondo per una dimensione di tile espressa in
metri.

| | Prima | Dopo |
|---|---|---|
| Facce degeneri (muro) | 1088 su 1632 | **0** |
| Facce degeneri (ponte) | 1410 su 2506 | **0** |
| Squilibrio densità texel | fino a 790× | **1,2-1,7×** |

Poiché le UV derivano direttamente dalle coordinate 3D, il collasso è matematicamente impossibile. Il
vantaggio collaterale è che le UV risultano in **scala reale**: la grana delle texture è coerente tra
oggetti diversi e il Tiling nei material resta a 1,1.

### Illuminazione in realtime, senza baking

Le superfici a colori piatti low poly traggono poco beneficio dalla global illumination indiretta, e il
baking avrebbe richiesto un secondo canale UV dedicato alle lightmap. La scena usa quindi solo
illuminazione dinamica: una Directional Light e una Point Light in ogni lanterna, con post-processing via
Volume URP (Tonemapping, Bloom, Color Adjustments, White Balance, Vignette).

Gli oggetti fissi restano marcati **Batching Static** per lo Static Batching, che è indipendente dal
baking dell'illuminazione.

### Collisioni

I collider sono primitive (Box, Capsule, Sphere) ovunque possibile, non Mesh Collider: costano meno e
soprattutto evitano collisioni indesiderate con i dettagli decorativi. Sull'albero, per esempio, un
Mesh Collider comprenderebbe anche la chioma e il giocatore resterebbe incastrato tra le fronde, quindi
si usa una capsula limitata al tronco.

Le armi a terra usano `Physics.IgnoreCollision` verso il solo collider del giocatore: continuano a
cadere e appoggiarsi normalmente sul resto della scena, ma non ostacolano il passaggio.

### Audio interamente originale

Tre file, nessun materiale di terze parti.

**Musica** — tema di 32 battute in 4/4 a 72 BPM, in Re maggiore su **scala pentatonica**
(Re-Mi-Fa#-La-Si). Koto per il tappeto armonico, shakuhachi per la melodia, celesta per i rintocchi.
Eliminando quarto e settimo grado spariscono i semitoni di tensione: da qui il colore orientale.

**Acqua e vento** — sintetizzati da zero in Audacity, senza registrazioni. L'acqua parte da rumore
marrone equalizzato con enfasi sulle medie e un Wahwah a 0,3 Hz che trasforma il rumore piatto in
gorgoglio; il vento da rumore rosa con acuti tagliati e un tremolo sinusoidale a 0,15 Hz che genera le
raffiche.

Tutti i loop sono chiusi con **crossfade incrociato a potenza costante**. Il file musicale è tagliato
alla durata metrica esatta (32 × 4 × 60/72 = 106,667 s) perché il periodo del loop coincida con la
griglia delle battute.

Acqua e vento sono in **mono**: Unity spazializza in 3D solo i clip mono, mentre un file stereo con
Spatial Blend a 1 non viene percepito provenire dalla direzione corretta. La musica resta stereo perché
è diffusa, senza posizione nello spazio.

---

## Struttura

```
Assets/
├── Audio/
│   ├── Music/        MUS_Garden_Theme.wav
│   └── Ambient/      AMB_Water_Loop.wav, AMB_Wind_Loop.wav
├── Models/           FBX importati, per collection
│   ├── Bridge/  Dojo/  Enviroment/  Weapons/
├── Materials/        Material URP/Lit
├── Textures/         Texture PNG
├── Scripts/          Sistema di interazione (C#)
├── Prefabs/
├── Scenes/           SampleScene.unity
├── Settings/         URP Asset e Renderer Data
└── StarterAssets/    Controller in prima persona (Unity Technologies)
```

I sorgenti di modellazione (`.blend`), texture (`.xcf`), partitura (`.mscz`) e progetto Audacity
(`.aup3`) non fanno parte di questo repository: qui sono presenti solo gli asset esportati e importati
in Unity.

---

## Strumenti utilizzati

| Strumento | Impiego |
|---|---|
| **Unity 6.7** (URP) | Integrazione, materiali, illuminazione, gameplay |
| **Blender 5.1** | Modellazione, UV, export FBX |
| **GIMP 3.2** | Texture (Base Color, Roughness, Normal) |
| **MuseScore Studio 4** | Composizione musicale |
| **Audacity** | Sintesi e rifinitura dei suoni ambientali |
| **Python** (bmesh) | Scripting Blender per la riscrittura delle UV |

**Add-on Blender**: ACT Game Asset Creation Toolset (export verso Unity), Extra Mesh Objects,
Instant Clean, LoopTools.

---

## Stato

Progetto completo: modellazione, texturing, materiali, illuminazione, gameplay e audio.

**Autore** — De Donno Alfredo

---

## Licenza

Distribuito con licenza **MIT** — vedi il file [LICENSE](LICENSE) per il testo completo.
