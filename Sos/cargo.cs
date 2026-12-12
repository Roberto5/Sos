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
                    foreach (IMyTerminalBlock block in this.blocks)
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
                if (this.Containers.Count>0)
                {
                    this.Containers.Sort((a,b)=>a.Priority.CompareTo(b.Priority));
                }

            }
        }
        

        
    }
}