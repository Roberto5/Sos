# Ship Operative System

questo script gestisce un astronave in varie situazioni.

## Sommario

- [Ship Operative System](#ship-operative-system)
  - [Sommario](#sommario)
  - [cargo management](#cargo-management)
    - [comands](#comands)
    - [program block custom data](#program-block-custom-data)
    - [container Custom Data](#container-custom-data)
    - [refinery Custom Data](#refinery-custom-data)
    - [connector Custom Data](#connector-custom-data)
    - [assembler Custom Data](#assembler-custom-data)
  - [docking](#docking)
    - [program block custom data](#program-block-custom-data-1)
  - [considerazioni](#considerazioni)
  - [TODO](#todo)
  - [appunti e considerazioni](#appunti-e-considerazioni)
  - [blocks.cs](#blockscs)
    - [setting.cs](#settingcs)


## cargo management

scansiona gli inventari della nave e distribuisce automaticamente il carico in base alle necessità.

### comands

- **unload** : svuota la nave
- **sort** : organizza il carico come definito dai custom data del container
- **load** : carica la nave con gli oggetti presenti nei custom data del programblock
- **eject** [on/off] : espelle il carico dalla nave tramite connettore definito. 
- **set** key:value : imposta un valore per una chiave specifica
- **event** <name> : attiva un evento

### program block custom data

```INI
[cargo]
load=stone:10,<name>:<number>,ammo:5
fillTrigger={name of block},n{other block}
fillThreshold=100

```
- **load**: lista degli oggetti da caricare nella nave. ogni oggetto è separato da una virgola. il nome dell'oggetto è seguito da due punti e il numero.
è possibile caricare anche un certo tipo di oggetti, per esempio `component:10` e caricare tutti gli oggetti di quel tipo.
- **fillTrigger**: nome del blocco che viene attivato in caso di superamento del limite di carico
n{nome blocco} ha un comportamento invertito
- **fillThreshold**: percentuale di carico

```ini
[data]
containers={container names},{ecc}
```

dati per l'interscambio di dati tra program block
- **containers**: lista dei nomi dei container tra parentesi graffe.

### container Custom Data 

```INI
[container]
;tipo di oggetti ammessi
type=ammo,ore,component,tools,ingot,misc
;numero minimo di oggetti
min=10
Priority=1
```

- **type**: oggetti ammessi separati dalle virgole. i valori possono essere oltre a ammo,ore,component,tools,misc (tutto il resto è considerato come misc) anche i nomi degli oggetti.
- **min**: numero minimo di oggetti che devono essere presenti nel container. 
- **Priority**: priorità del container.

### refinery Custom Data 

```INI
[refinery]
;ordine di raffinazione
order=iron,cobalt,stone
```
- **order**: ordine in cui i minerali vengono processati.

senza una dichiarazione dell'order lo script inserira in coda quantità simili di ciascun minerale.



### connector Custom Data 

```INI
[connector]
;oggetti da gettare
eject=grave,stone
;soglia di espulsione
Threshold=10
ShipWeight=90
auto=true
```
- **eject**: oggetti da espellere.
- **Threshold**: soglia di espulsione, espellere gli oggetti quando raggiungono un certo numero
- **ShipWeight**: percentuale del peso massimo che la nave può portare, oltre il quale il connettore scarica
- **auto**: se falso, il connettore espelle solo sotto comando

### assembler Custom Data 

```INI
[assembler]
buildList=steelPlate,artilleryShell
min=10
```
- **buildList**: lista di oggetti da costruire.
- **min**: numero minimo di oggetti da avere nel inventario

## docking

gestisce il comportamento della nave quando si collega.
di default quando una nave si collega a una griglia di ordine superiore disattiva motori, 
mette in carica batterie e serbatoi d'idrogeno. 
l'ordine di griglia è il seguente:

`Station -> carrier -> ship `

una nave di tipo tank rifornisce tutti ordini di griglia, eccetto quelle definite supply

### program block custom data

```INI
[docking]
;default ship, or station,carrier, tank
shipType=ship
supply={name of grid},{another grid}
battery=true
thrust=true
block={block},n{name of block}
empty=false
fillH2=true
; default value 'all' 
connector={connector},n{name of connector}
```
- **shipType**: tipo di nave. decide quale nave ha la priorità e su cosa
- **supply**: nome della griglia da cui rifornirsi in caso la nave sia tank
- **battery**: se true, la nave carica la batteria quando si collega
- **thrust**: se true, la nave spegne i propulsori quando si collega
- **block**: blocco da attivare o disattivare con n{nome} quando si collega
- **empty**: se true, la nave svuota l'inventario quando si collega
- **fillH2**: se true, la nave carica i serbatoli di idrogeno quando si collega
- **connector**: connettore da controllare. per default 'all' che controlla tutti i connettori.
  con valore n{nome} aggiunge tutti tranne nome. con valori {nome} controlla solo quei valori.

## considerazioni

MyInventoryItem ha Type.TypeId

string typeId = item.Type.TypeId;

if (typeId == "MyObjectBuilder_AmmoMagazine") { /* ammo */ }
else if (typeId == "MyObjectBuilder_Ore") { /* ore */ }
else if (typeId == "MyObjectBuilder_Component") { /* component */ }
utensili MyObjectBuilder_PhysicalGunObject
MyObjectBuilder_Ingot

  ## TODO

  - [x] definire classe setting
    
  - [ ] valutare l'uso combinato di PB e event controller.
  - [ ] assistenza al docking tramite raycast o sensori.
  - [ ] interconnessione tra griglie.
  
## appunti e considerazioni

## blocks.cs

Le velocità sono disponibili in `Refinery.RefiningRates`, indicizzate per subtype del minerale (incluso `Scrap`):
- `OrePerSecond`: minerale consumato al secondo.
- `IngotsPerSecond`: lingotti prodotti al secondo, indicizzati per subtype; la pietra produce più tipi di lingotto e `Scrap` produce ferro.

I valori sono quelli di una raffineria standard (fattore `RefineSpeed=1.3`). Le ricette e i tempi base provengono da `Content/Data/Blueprints.sbc`; il fattore della raffineria è definito in `Content/Data/CubeBlocks/CubeBlocks_Production.sbc`. La raffineria base usa un fattore diverso (`0.65`) e i moduli di velocità o resa modificano i valori effettivi.
Riferimento: [Refinery - Space Engineers Wiki](https://spaceengineers.wiki.gg/wiki/Refinery).

### setting.cs
ha senso usare lista IMyShipConnector e non il wrapper per i connettori?
- [x] **si** la gestione del docking non usa i parametri ini
- [ ] **no** se serve leggere i paramentri ini devi implementarla in futuro.