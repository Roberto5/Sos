- [unload](#unload)
- [sort](#sort)
- [load](#load)
- [eject](#eject)
- [event](#event)
  - [connessione](#connessione)
- [todo](#todo)
- [appunti](#appunti)


# unload

scarica la nave in un altra griglia. e restituisce un true se ce la fa.
- [x] controlla se sono presenti griglie connesse, come fare?
- [x] cerca una griglia superiore o dello stesso livello connessa. 
- [x] cerca se è presente un PB che esegue Sos e legge i customData alla ricerca dei container
- [x] altrimenti cerca i container della griglia
- [x] riempie i container a seconda della priorità.
- [x] se i container hanno regole trigghera il sort

# sort

connector
prima controlla se c'è un connettore che deve espellere automaticamente.

scorre tutti i conainer,
-guarda se il container ha regole
    - controlla se gli item dentro rispettano le regole. 
      - controlla il malore minimo
      - se no li mette in svuotamento e cerca un container che accetta quei componenti
    - controlla se è pieno, in caso controario lo contrascegna per essere riempito
- appena trova un container da riempire inizia a riempirlo da altri inventari
  -  non container se non ha regole
  -  anche container se ha regole
  -  se non trova elementi da riempire e ci sono regole min non rispettare manda in produzione

assembler

- controlla se l'inventario non sia saturato di materiali
- controlla se deve mettere in coda oggetti
  
raffinery

-controllare se una raffineria ha un ordine di raffinazione
-in caso contrario imposta quantità equi-raffinanti dei vari minerali presenti
    - definire un tempo di raffinazione standard e quanti slot occupare

mineral/rate = time
time+rate= mineral

# load

cercare una griglia di ordine superiore, oppure una griglia  definita supply
HACK  ordinare il vettore container a seconda dei item ammessi per velocizzare il carico

# eject

imposta il/i connettore/i di scarco in eject, e inizia a riempirlo con gli item ammessi.

# event

triggera un evento.

## connessione
connesso a una griglia


# todo
- [x] ordinare i container a seconda della priorità
- [ ] **unload** : svuota la nave
- [ ] **sort** : organizza il carico come definito dai custom data del container
- [ ] **load** : carica la nave con gli oggetti presenti nei custom data del programblock
- [x] **eject** [on/off] : espelle il carico dalla nave tramite connettore definito. 
- [ ] **set** key:value : imposta un valore per una chiave specifica
- [ ] **event** <name> : attiva un evento
  
# appunti

ha senso avere una lista di saldatrici? l'idea è scaricare ogni tanto i componenti che un bug accumula nelle saldatrici, ma potrebbe farlo automaticamente sort senza accumulare dati.