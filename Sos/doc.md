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
  - [todo](#todo)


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
fillWarn={name of block},n{other block}
fillThreshold=10

```
- **load**: lista degli oggetti da caricare nella nave. ogni oggetto è separato da una virgola. il nome dell'oggetto è seguito da due punti e il numero.
è possibile caricare anche un certo tipo di oggetti, per esempio `component` e caricare tutti gli oggetti di quel tipo.
- **fillWarn**: nome del blocco che viene attivato in caso di superamento del limite di carico
n{nome blocco} ha un comportamento invertito
- **fillThreshold**: percentuale di carico

### container Custom Data 

```INI
[container]
;tipo di oggetti ammessi
type=ammo,ore,component,tools,misc
;numero minimo di oggetti
min=10
Priority=1
```

- **type**: oggetti ammessi separati dalle virgole. i valori possono essere oltre a ammo,ore,component,tools,misc anche i nomi
- **min**: numero minimo di oggetti che devono essere presenti nel container. 
- **Priority**: priorità del container.

### refinery Custom Data 

```INI
[refinery]
;ordine di raffinazione
order=iron,cobalt,stone
```
- **order**: ordine in cui i minerali vengono processati.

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
- **auto**: se true, il connettore espelle solo sotto comando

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

  ## todo

  - [ ] valutare l'uso combinato di PB e event controller.
  - [ ] assistenza al docking tramite raycast o sensori.
  - [ ] interconnessione tra griglie.