// <mdk sortorder="5" />
using Sandbox.Game.Entities.Blocks;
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
        class GridHandler
        {
            public IMyProgrammableBlock Pb = null;
            public ShipType type = ShipType.Ship;
            public IMyCubeGrid grid;
            public MyIni ini=null;
            public List<Container> containers =new List<Container>();
            public GridHandler(IMyCubeGrid grid, IMyProgrammableBlock pb = null)
            {
                this.Pb = pb;
                if (grid==null) throw new ArgumentNullException(nameof(grid), "grid cannot be null");
                this.grid=grid;
                MyIni ini = getINI(pb);
                if (ini != null)
                {
                    this.ini=ini;
                    switch (ini.Get("docking", "shipType").ToString().ToLower())
                    {
                        case "tank": // tank
                            this.type = ShipType.Tank;
                            break;
                        default:
                        case "ship": // ship
                            this.type = ShipType.Ship;
                            break;
                        case "station": // station
                            this.type = ShipType.Station;
                            break;
                        case "carrier": // carrier
                            this.type = ShipType.Carrier;
                            break;
                    }
                }
            }
        }
    }
}