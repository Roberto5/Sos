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
                    if (containersT.Count==0) return false;
                }
                // TODO trasferisco nel target
                return true;
            }
            private bool Transfer(IMyCargoContainer source,IMyCargoContainer destination,List<item> items)
            {

                return true;
            }
        }



    }
}