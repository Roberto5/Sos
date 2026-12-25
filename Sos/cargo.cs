// <mdk sortorder="3" />
using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI.Ingame;
using Sandbox.ModAPI.Interfaces;
using SpaceEngineers.Game.ModAPI.Ingame;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using VRage;
using VRage.Collections;
using VRage.Filesystem.FindFilesRegEx;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Ingame.Utilities;
using VRage.Game.ObjectBuilders.Definitions;
using VRageMath;

namespace IngameScript
{
    public partial class Program : MyGridProgram
    {


        class Cargo
        {
            List<Container> Containers = new List<Container>();
            List<Refinery> refineries = new List<Refinery>();
            List<Assembler> assemblers = new List<Assembler>();
            List<Connector> connectors = new List<Connector>();
            //List<IMyShipWelder> welders = new List<IMyShipWelder>();
            List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
            List<IMyTerminalBlock> otherBlocks = new List<IMyTerminalBlock>();
            bool Ejecting = true;
            /**
            * take all inventory block
            */
            public Cargo(IMyCubeGrid grid)
            {
                List<IMyTerminalBlock> temp = new List<IMyTerminalBlock>();
                MyGTS.GetBlocksOfType<IMyTerminalBlock>(temp, b => b.CubeGrid.EntityId == grid.EntityId && b.HasInventory);
                if (temp?.Count > 0)
                {
                    this.blocks = temp;
                    ConnectedGrid.Clear();
                    foreach (IMyTerminalBlock block in this.blocks)
                    {
                        if (block.CubeGrid != null && !block.IsSameConstructAs(PB))
                        {//grid is not the same as the current one
                            if (ConnectedGrid.ContainsKey(block.CubeGrid.EntityId))
                            {
                                if (block is IMyProgrammableBlock)
                                {
                                    if (block.CustomData.Contains("shipType"))
                                    {
                                        ConnectedGrid[block.CubeGrid.EntityId] = new GridHandler(block.CubeGrid, block as IMyProgrammableBlock);
                                    }
                                }
                            }
                            else ConnectedGrid[block.CubeGrid.EntityId] = new GridHandler(block.CubeGrid, block is IMyProgrammableBlock ? block as IMyProgrammableBlock : null);

                        }
                        else
                        {
                            //blocchi della stessa griglia
                            string blocktype = this.GetBlockType(block);
                            switch (blocktype)
                            {
                                case "Container": this.Containers.Add(new Container(block as IMyCargoContainer)); break;
                                case "Assembler": this.assemblers.Add(new Assembler(block as IMyAssembler)); break;
                                case "Refinery": this.refineries.Add(new Refinery(block as IMyRefinery)); break;
                                case "Connector":
                                    if (block.CustomData.Contains("[Connector]"))
                                    {
                                        Connector t = new Connector(block as IMyShipConnector);
                                        if (!t.isEmptyCustomData) this.connectors.Add(t);
                                        else this.otherBlocks.Add(block);
                                    }
                                    else this.otherBlocks.Add(block);
                                    break;
                                //case "Welder": this.welders.Add(block as IMyShipWelder); break;
                                case "Inventory": this.otherBlocks.Add(block); break;
                            }
                        }
                    }
                }
                if (this.Containers.Count > 0)
                {
                    this.Containers.Sort((a, b) => a.Priority.CompareTo(b.Priority));
                }

            }
            private string GetBlockType(IMyTerminalBlock block)
            {
                if (block is IMyLargeInteriorTurret) return "";
                if (block is IMyAssembler) return "Assembler";
                if (block is IMyCargoContainer) return "Container";
                if (block is IMyShipWelder) return "Welder";
                if (block is IMyShipConnector) return "Connector";
                if (block is IMyRefinery) return "Refinery";
                if (block is IMyConveyorSorter
                    || block is IMyShipDrill
                    || block is IMyShipGrinder
                    //|| block is IMyGasGenerator
                    || block is IMyGasTank
                    //|| block is IMyReactor
                    //|| block is IMyLargeConveyorTurretBase
                    //|| block is IMyUserControllableGun
                    ) return "Inventory";
                return "";
            }
            /*
            *scarica la nave in un altra griglia. e restituisce un true se ce la fa.
            */
            public bool Unload()
            {
                // ci sono griglie connesse?
                if (ConnectedGrid.Count < 1)
                {
                    return false;
                }
                bool find = false;
                GridHandler target = null;
                //cerci una griglia più alta o dello stesso livello
                foreach (GridHandler grid in ConnectedGrid.Values)
                {
                    find = grid.type > Settings.type;
                    target = grid;
                    if (find) break;
                }
                bool needSort = false;
                //container destinazione
                List<Container> containersT = new List<Container>();
                //sorgente
                List<IMyTerminalBlock> source = new List<IMyTerminalBlock>();
                foreach (IMyTerminalBlock block in this.blocks)
                {
                    //container nella griglia di arrivo
                    if (block.CubeGrid.EntityId == target.grid.EntityId && block is IMyCargoContainer)
                    {
                        Container item = new Container(block as IMyCargoContainer);
                        containersT.Add(item);
                        needSort = needSort || item.Type.Count > 0;
                    }
                    //cerci i blocchi con inventario >0 nella griglia di partenza
                    if (block.CubeGrid.EntityId == PB.CubeGrid.EntityId
                    && block.HasInventory && block.GetInventory().ItemCount > 0)
                    {
                        source.Add(block);
                    }
                }

                // cerco container dal pb
                List<Container> tempC = new List<Container>();
                if (target.Pb != null && target.ini != null)
                {
                    string containers = target.ini.Get("data", "containers").ToString().Trim();
                    if (!string.IsNullOrEmpty(containers))
                    {
                        string[] containerList = containers.Split(',');
                        foreach (string container in containerList)
                        {
                            string name = "";
                            parseBraces(container, out name);
                            IMyCargoContainer temp = MyGTS.GetBlockWithName(name) as IMyCargoContainer;
                            if (temp != null)
                            {
                                Container item = new Container(temp);
                                tempC.Add(item);
                                needSort = needSort || item.Type.Count > 0;
                            }
                        }
                    }
                }
                //se trovo container dal PB uso quelli
                if (tempC.Count > 0) containersT = tempC;
                //non ho trovato container nella destinazione
                containersT.Sort();
                if (containersT.Count == 0) return false;
                else target.containers = containersT;

                //inizio il trasferimento
                bool unload = true;
                foreach (IMyTerminalBlock src in source)
                {
                    TransferResult result;
                    do
                    {
                        // cerco un container adatto
                        bool found = false;
                        Container dest = null;
                        for (int i = 0; i < containersT.Count && !found; i++)
                        {
                            found = !containersT[i].Block.GetInventory().IsFull;
                            if (found)
                            {
                                dest = containersT[i];
                            }
                            else
                            {
                                containersT.RemoveAt(i);
                                i--;
                            }
                        }
                        if (!found) return false;
                        result = Transfer(src, dest.Block as IMyTerminalBlock);
                        unload = unload && result.success;
                        if (result.destFull) containersT.Remove(dest);
                    }
                    while (result.destFull || !result.success || result.partial);

                }
                if (needSort) this.Sort(target);
                return unload;
            }
            /**
            * ordina i container nella griglia
            */
            public bool Sort(GridHandler grid = null)
            {
                if (grid == null) grid = new GridHandler(PB.CubeGrid);
                //TODO implementa
                /*# sort


assembler

- controlla se l'inventario non sia saturato di materiali
- controlla se deve mettere in coda oggetti
  
raffinery

-controllare se una raffineria ha un ordine di raffinazione
-in caso contrario imposta quantità equi-raffinanti dei vari minerali presenti
    - definire un tempo di raffinazione standard e quanti slot occupare

mineral/rate = time
time+rate= mineral*/
                // ci sono connettori da processare?
                bool processConnector = false;
                if (this.connectors.Count > 0)
                {

                    foreach (Connector C in this.connectors)
                    {
                        if (C.Auto || this.Ejecting) // inizio a espellere
                        {
                            processConnector = true;
                            this.EjectHandler(C);
                        }
                    }
                }
                if (processConnector) return true;

                if (grid.grid.EntityId != PB.CubeGrid.EntityId && grid.Pb == null)
                {// ordino i container di un altra nave che non ha Sos attivo!
                    foreach (Container dest in grid.containers)
                    {//lista ordinata per priorità
                        IMyInventory destinv = dest.Block.GetInventory();
                        List<MyInventoryItem> items = new List<MyInventoryItem>();
                        destinv.GetItems(items);
                        List<item> itemToMove = new List<item>();
                        Dictionary<MyItemType,MyFixedPoint> itemToRetrieve = new Dictionary< MyItemType,MyFixedPoint>();
                        if (dest.Type.Count > 0 && !dest.Type.Contains("all"))
                        {
                            //controllo che item ci sono, se possono stare li o se servono altri
                            foreach (MyInventoryItem i in items)
                            {
                                bool filter = false;
                                // è presente la categoria?
                                string[] cat = i.Type.TypeId.Split('_');
                                if (cat.Length > 1)
                                {

                                    string category = cat[1];
                                    switch (category)
                                    {
                                        case "AmmoMagazine": category="ammo"; break;
                                        case "PhysicalGunObject": category="tools"; break;
                                        default: category=category.ToLower(); break;
                                    }
                                    filter = dest.Type.Contains(category);
                                }
                                filter=filter || dest.Type.Contains(i.Type.SubtypeId.ToLower());
                                //item it = new item(i.Type,i.Amount);
                                if (filter)
                                {
                                    if (i.Amount<dest.Min)
                                    {
                                        if (itemToRetrieve.ContainsKey(i.Type))
                                        {
                                            itemToRetrieve[i.Type]-=i.Amount;
                                            if (itemToRetrieve[i.Type]<=0)
                                            {
                                                itemToRetrieve.Remove(i.Type);
                                            }
                                        }
                                        else
                                        {
                                            itemToRetrieve[i.Type]=dest.Min-i.Amount;
                                        }
                                    }
                                }
                                else itemToMove.Add(new item(i.Type,i.Amount));
                            }
                            if (itemToRetrieve.Count>0 || itemToMove.Count>0) //dobbiamo trasferire
                            {
                                bool go=true;
                                for (int i=0; i<grid.containers.Count && go; i++)
                                {
                                    Container src= grid.containers[i];
                                    if (dest.Block.EntityId!=src.Block.EntityId)
                                    {
                                        //TODO vedere se può ricevere o dare
                                    }
                                }
                            }
                        }
                    }
                }

                // gestione dei container
                /*scorre tutti i conainer,
                -guarda se il container ha regole
                    - controlla se gli item dentro rispettano le regole. 
                      - controlla il malore minimo
                      - se no li mette in svuotamento e cerca un container che accetta quei componenti
                    - controlla se è pieno, in caso controario lo contrascegna per essere riempito
                - appena trova un container da riempire inizia a riempirlo da altri inventari
                  -  non container se non ha regole
                  -  anche container se ha regole
                  -  se non trova elementi da riempire e ci sono regole min non rispettare manda in produzione
                */
                foreach (Container C in this.Containers)
                {
                    bool hasRules = C.Min > 0 || C.Type.Count > 0;
                    if (hasRules)
                    {

                    }
                    else
                    {// cerco blocchi non container per riempire il container

                    }
                }



                return true;
            }
            /**
            * eject item with connecotors
            * @param bool status if null toggle the status.
            */
            public void Eject(bool? status = null)
            {
                this.Ejecting = status ?? !this.Ejecting;
                if (this.connectors.Count > 0 )
                {
                    foreach (Connector C in this.connectors)
                        if (this.Ejecting) this.EjectHandler(C);
                        else C.Block.ThrowOut=false;
                }
            }
            private bool EjectHandler(Connector block)
            {
                if (block == null) return false;
                //controllo la lista di espulsione
                if (block.Eject.Count > 0)
                {
                    //attivo l'espulsione
                    block.Block.ThrowOut = true;
                    if (block.Eject[0].ToLower().Trim() == "all")
                    {//tutto
                        block.Block.CollectAll = true;
                    }
                    else
                    {
                        List<item> items = new List<item>();
                        foreach (string b in block.Eject)
                            items.Add(item.Make(b, -1));
                        //cerco negli inventari i blocchi
                        foreach (IMyTerminalBlock srcInv in this.blocks)
                        {
                            if (srcInv.GetInventory().ItemCount > 0)
                            {
                                TransferResult result = this.Transfer(srcInv, block.Block, items);
                                if (!result.success) continue;
                                if (result.destFull) break;//aspettiamo che si svuoti il connettore
                            }
                            if (srcInv.GetInventory(1)?.ItemCount > 0)//cerco un secondo inventario
                            {
                                TransferResult result = this.Transfer(srcInv, block.Block, items, new int[] { 1, 0 });
                                if (!result.success) continue;
                                if (result.destFull) break;//aspettiamo che si svuoti il connettore
                            }
                        }
                    }
                }
                return true;
            }
            class TransferResult
            {
                public bool success = false;
                public bool partial = false;
                public bool destFull = false;
                public List<item> items = new List<item>();
            }
            /**
            * trasferisce gli oggetti da un blocco all'altro
            * @param source blocco sorgente
            * @param destination blocco di destinazione
            * @param items lista degli oggetti da trasfferire null per trasferirli tutti
            * @param inventory indici dell'inventario da utilizzare 
            * @return 
            */
            private TransferResult Transfer(IMyTerminalBlock source, IMyTerminalBlock destination, List<item> items = null, int[] inventory = null)
            {
                TransferResult result = new TransferResult();
                // controlla se sono presenti blocchi e se hanno inventario
                if (source == null)
                {
                    L.Error("Source block is null.");
                    return result;
                }
                if (destination == null)
                {
                    L.Error("Destination block is null.");
                    return result;
                }
                if (source.EntityId == destination.EntityId)
                {
                    L.Error("Source and destination are the same block.");
                    return result;
                }
                if (!source.HasInventory)
                {
                    L.Error("Source block does not have an inventory.");
                    return result;
                }
                if (!destination.HasInventory)
                {
                    L.Error("Destination block does not have an inventory.");
                    return result;
                }
                int srcIndex = inventory != null && inventory.Length > 0 ? inventory[0] : 0;
                int dstIndex = inventory != null && inventory.Length > 1 ? inventory[1] : 0;

                if (srcIndex < 0 || srcIndex >= source.InventoryCount ||
                    dstIndex < 0 || dstIndex >= destination.InventoryCount)
                {
                    return result;
                }
                IMyInventory srcInv = source.GetInventory(srcIndex);
                IMyInventory dstInv = destination.GetInventory(dstIndex);
                if (srcInv == null || dstInv == null)
                {
                    L.Error("Inventory is null");
                    return result;
                }
                //teoricamente non dovresti avviare questa funzione senza controllare prima
                // per sicurezza ri controllo
                if (!srcInv?.IsConnectedTo(dstInv) ?? false)
                {
                    L.Error(source.CustomName + " and "
                                    + destination.CustomName + " aren't connected.");
                    return result;
                }
                // sorgente vuoto TODO aggiungere messagio di vuoto?
                if (srcInv.ItemCount == 0) return result;
                // shame for you se invochi questa funzione verso un container pieno
                if (dstInv.IsFull)
                {
                    L.Error("Destination inventory is full.");
                    result.destFull = true;
                    return result;
                }

                List<MyInventoryItem> srcItems = new List<MyInventoryItem>();
                if (items == null) //trasferisco tutto
                {
                    srcInv.GetItems(srcItems);

                    for (int i = srcItems.Count - 1; i >= 0 && !result.destFull; i--)
                    {

                        MyFixedPoint before = srcInv.GetItemAmount(srcItems[i].Type);
                        bool trasfer = srcInv.TransferItemTo(dstInv, srcItems[i]);
                        result.success = result.success || trasfer;
                        MyFixedPoint after = srcInv.GetItemAmount(srcItems[i].Type);

                        if (dstInv.IsFull)
                        {
                            L.Print("destination is now full.");
                            result.destFull = true;
                        }
                    }
                    List<MyInventoryItem> remaining = new List<MyInventoryItem>();
                    srcInv.GetItems(remaining);
                    if (remaining.Count > 0)
                    {
                        result.partial = true;
                        foreach (MyInventoryItem remainingItem in remaining)
                        {
                            result.items.Add(new item(
                                remainingItem.Type,
                                remainingItem.Amount));
                        }
                    }

                    return result;
                }


                srcInv.GetItems(srcItems, it =>
                {
                    bool find = false;
                    for (int i = 0; i < items.Count && !find; i++)
                        find = items[i].Type == it.Type;
                    return find;
                });
                // ho una lista di item da trasferire filtrata coi soli item da trasferire
                // se destinazione è piena si ferma
                List<item> remainingItems = new List<item>();
                items.ForEach(i => remainingItems.Add(i.Copy()));
                for (int i = 0; i < srcItems.Count && !result.destFull; i++)
                {
                    MyInventoryItem input_item = srcItems[i];
                    bool find = false;
                    MyFixedPoint S_amount = 0;
                    int j = 0;
                    for (; j < remainingItems.Count && !find; j++)
                    {
                        find = remainingItems[j].Type == input_item.Type;
                        if (find) S_amount = remainingItems[j].Amount;

                    }
                    j--;
                    if (!find)
                    {
                        /*6. Eccezione per un caso potenzialmente normale — righe 310-314

L’eccezione non è necessaria: la mancata corrispondenza può verificarsi perché:

uno stack cambia tra GetItems e il trasferimento;
la lista è stata modificata dal chiamante;
il contenuto dell’inventario cambia durante l’esecuzione.
Soluzione: rimuovere l’eccezione e saltare semplicemente lo stack non trovato oppure registrare un errore.

risposta: non credo che quel percorso venga mai attivato, perchè tra GetItems e TransferItemTo passeranno
qualche decimo di secondo a essere generosi, nessun umano riesce a spostare un icona da un punto all'altro col mouse
e lo script non andrà a modificare l'inventario sorgente mentre è in corso questa funzione.
sempre pronto a ricredermi se mi porti valide argomentazioni.
*/
                        // potremmo considerarlo un easter egg ?
                        throw new Exception("come diavolo hai fatto?");
                    }
                    if (S_amount > 0)
                    {
                        MyFixedPoint toTransfer = (S_amount > input_item.Amount) ? input_item.Amount : S_amount;
                        MyFixedPoint before = srcInv.GetItemAmount(input_item.Type);
                        bool movedAny = srcInv.TransferItemTo(dstInv, input_item, toTransfer);
                        result.success = result.success || movedAny;
                        MyFixedPoint after = srcInv.GetItemAmount(input_item.Type);
                        MyFixedPoint moved = before - after;
                        remainingItems[j].Amount -= moved;
                    }
                    else
                    {// ammount=-1 trasferisco tutto il tipo di oggetto
                        bool movedAny = srcInv.TransferItemTo(dstInv, input_item);
                        result.success = result.success || movedAny;
                    }
                    //ne abbiamo abbastanza?


                    if (dstInv.IsFull) //è pieno 
                    {
                        L.Print("destination is now full.");
                        result.destFull = true;
                    }

                }
                for (int i = 0; i < remainingItems.Count; i++)
                {
                    if (remainingItems[i].Amount > 0)
                    {
                        result.items.Add(remainingItems[i]);
                    }
                }
                result.partial = result.items.Count > 0;
                return result;
            }



        }
    }
}