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
                            IMyCargoContainer container = block as IMyCargoContainer;
                            if (container != null)
                            {
                                this.Containers.Add(new Container(container));
                            }
                            else
                            {
                                IMyRefinery refinery = block as IMyRefinery;
                                if (refinery != null)
                                {
                                    this.refineries.Add(new Refinery(refinery));
                                }
                                else
                                {
                                    IMyAssembler assembler = block as IMyAssembler;
                                    if (assembler != null)
                                    {
                                        this.assemblers.Add(new Assembler(assembler));
                                    }
                                    else
                                    {
                                        IMyShipConnector connector = block as IMyShipConnector;
                                        if (connector != null)
                                        {
                                            if (connector.CustomData.Contains("[Connector]"))
                                            {
                                                Connector t = new Connector(connector);
                                                if (!t.isEmptyCustomData) this.connectors.Add(t);
                                            }

                                        }
                                        /*else
                                        {
                                            IMyShipWelder welder = block as IMyShipWelder;
                                            if (welder != null)
                                            {
                                                this.welders.Add(welder);
                                            }
                                            //****************************************************************  
                                        }*/
                                    }
                                }
                            }
                        }

                    }
                }
                if (this.Containers.Count > 0)
                {
                    this.Containers.Sort((a, b) => a.Priority.CompareTo(b.Priority));
                }

            }
            /*
            # unload

scarica la nave in un altra griglia. e restituisce un true se ce la fa.

- [ ] riempie i container a seconda della priorità o dei blocchi ammessi.
            */
            public bool Unload()
            {
                if (ConnectedGrid.Count < 1)
                {
                    return false;
                }
                bool find = false;
                GridHandler target = null;
                foreach (GridHandler grid in ConnectedGrid.Values)
                {
                    find = grid.type > Settings.type;
                    target = grid;
                    if (find) break;
                }


                List<Container> containersT = new List<Container>();
                if (target.Pb != null && target.ini != null)
                {
                    string containers = target.ini.Get("data", "containers").ToString().Trim();
                    if (string.IsNullOrEmpty(containers))
                    {
                        string[] containerList = containers.Split(',');

                        foreach (string container in containerList)
                        {
                            string name = "";
                            parseBraces(container, out name);
                            IMyCargoContainer temp = MyGTS.GetBlockWithName(name) as IMyCargoContainer;
                            if (temp != null)
                            {
                                containersT.Add(new Container(temp));
                            }
                        }
                    }

                }
                if (containersT.Count < 1)
                {
                    foreach (IMyTerminalBlock block in this.blocks)
                    {
                        if (block.CubeGrid.EntityId == target.grid.EntityId && block is IMyCargoContainer)
                        {
                            containersT.Add(new Container(block as IMyCargoContainer));
                        }
                    }
                    if (containersT.Count == 0) return false;
                }
                // TODO trasferisco nel target
                return true;
            }
            class TransferedItem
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
            * @return [transfer]="true" or "false" [error]="messaggio"
            */
            private TransferedItem Transfer(IMyTerminalBlock source, IMyTerminalBlock destination, List<item> items = null, int[] inventory = null)
            {
                TransferedItem result = new TransferedItem();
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

                if (inventory == null || inventory.Length == 0) inventory = new int[] { 0, 0 };
                IMyInventory srcInv = source.GetInventory(inventory[0]);
                if (inventory.Length < 2) inventory = new int[] { 0, 0 };
                IMyInventory dstInv = destination.GetInventory(inventory[1]);
                if (srcInv == null || dstInv == null)
                {
                    L.Error("Inventory is null or empty.");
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

                if (items == null)
                {
                    srcInv.GetItems(srcItems);

                    for (int i = srcItems.Count - 1; i >= 0; i--)
                    {

                        MyFixedPoint before = srcInv.GetItemAmount(srcItems[i].Type);
                        bool trasfer = srcInv.TransferItemTo(dstInv, srcItems[i]);
                        result.success = result.success || trasfer;
                        MyFixedPoint after = srcInv.GetItemAmount(srcItems[i].Type);
                        MyFixedPoint remain = before - after;
                        if (remain != 0) // c'è rimasto qualcosa
                        {
                            result.partial = true;
                            result.items.Add(new item(srcItems[i].Type, remain));
                        }
                        if (dstInv.IsFull)
                        {
                            if (remain != 0) i++;
                            L.Print("destination is now full.");
                            result.destFull = true;
                            result.partial = true;
                            for (int j = i; j >= 0; j--) //aggiugo tutti gli elementi restanti
                            {
                                result.items.Add(new item(srcItems[j].Type, srcItems[j].Amount));
                            }
                            return result;
                        }
                    }
                    return result;
                }

                //bool allTransferred = true;//todo utile?

                srcInv.GetItems(srcItems, it =>
                {
                    bool find = false;
                    for (int i = 0; i < items.Count && !find; i++)
                        find = items[i].Type == it.Type;
                    return find;
                });
                // ho una lista di item da trasferire
                // se destinazione è piena si ferma
                for (int i = 0; i < srcItems.Count && !result.destFull; i++)
                {
                    MyInventoryItem input_item = srcItems[i];
                    bool find = false;
                    MyFixedPoint S_amount = 0;
                    for (int j = 0; j < items.Count && !find; j++)
                    {
                        find = items[j].Type == input_item.Type;
                        if (find)
                        {
                            S_amount = items[i].Amount;
                            items.Remove(items[i]);
                        }
                    }
                    if (!find)
                    {
                        // potremmo considerarlo un easter egg ?
                        throw new Exception("come diavolo hai fatto?");
                    }
                    MyFixedPoint toTransfer = (S_amount > input_item.Amount) ? input_item.Amount : S_amount;
                    MyFixedPoint before = srcInv.GetItemAmount(input_item.Type);
                    bool movedAny = srcInv.TransferItemTo(dstInv, input_item, toTransfer);
                    result.success = result.success || movedAny;
                    MyFixedPoint after = srcInv.GetItemAmount(input_item.Type);
                    MyFixedPoint moved = before - after;

                    if (moved != 0)// c'è rimasto qualcosa
                    {
                        result.partial = true;
                        result.items.Add(new item(srcItems[i].Type, moved));
                    }

                    if (dstInv.IsFull) //è pieno 
                    {
                        L.Print("destination is now full.");
                        result.destFull = true;
                        if (moved != 0) i++;
                        for (int j = i; j < items.Count; j++)
                            result.items.Add(new item(srcItems[j].Type, srcItems[j].Amount));
                        break;
                    }
                }
                return result;
            }



        }
    }
}