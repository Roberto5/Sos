// <mdk sortorder="4" />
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
        public class Container
        {
            public IMyCargoContainer Block;
            public List<string> Type = new List<string>();
            public int Min = 0;
            public int Priority = 1;

            public Container(IMyCargoContainer block)
            {
                this.Block = block;
                if (block != null) ParseCustomData(getINI(block));
            }

            private void ParseCustomData(MyIni ini)
            {
                if (ini == null) return;

                this.Type = ParseCsvList(ini.Get("container", "type").ToString("").Trim());
                this.Min = Math.Max(0, ini.Get("container", "min").ToInt32(this.Min));
                this.Priority = ini.Get("container", "Priority").ToInt32(this.Priority);
            }

            public string Save()
            {
                MyIni ini = new MyIni();
                if (this.Type.Count > 0) ini.Set("container", "type", string.Join(",", this.Type));
                ini.Set("container", "min", this.Min.ToString());
                ini.Set("container", "Priority", this.Priority.ToString());
                return ini.ToString();
            }
        }

        public class Refinery
        {
            public IMyRefinery Block;
            public List<string> Order = new List<string>();

            public Refinery(IMyRefinery block)
            {
                this.Block = block;
                if (block != null) ParseCustomData(getINI(block));
            }

            private void ParseCustomData(MyIni ini)
            {
                if (ini == null) return;

                this.Order = ParseCsvList(ini.Get("refinery", "order").ToString("").Trim());
            }

            public string Save()
            {
                MyIni ini = new MyIni();
                if (this.Order.Count > 0) ini.Set("refinery", "order", string.Join(",", this.Order));
                return ini.ToString();
            }
        }

        public class Connector
        {
            public IMyShipConnector Block;
            public List<string> Eject = new List<string>();
            public int Threshold = 0;
            public ushort ShipWeight = 90;
            public bool Auto = false;
            public bool isEmptyCustomData = true;

            public Connector(IMyShipConnector block)
            {
                this.Block = block;
                if (block != null) this.isEmptyCustomData=!ParseCustomData(getINI(block));
            }

            private bool ParseCustomData(MyIni ini)
            {
                if (ini == null) return false;
                bool b=false;
                MyIniValue result=ini.Get("connector", "eject");
                b=b||result.IsEmpty;
                if (!result.IsEmpty) this.Eject = ParseCsvList(result.ToString("").Trim());
                result=ini.Get("connector", "Threshold");
                b=b||result.IsEmpty;
                this.Threshold = Math.Max(0, result.ToInt32(this.Threshold));
                result=ini.Get("connector", "ShipWeight");
                b=b||result.IsEmpty;
                int shipWeight = result.ToInt32(this.ShipWeight);
                this.ShipWeight = (ushort)Math.Max(0, Math.Min(100, shipWeight));
                result=ini.Get("connector", "auto");
                b=b||result.IsEmpty;
                this.Auto = result.ToBoolean(this.Auto);
                return b;
            }

            public string Save()
            {
                MyIni ini = new MyIni();
                if (this.Eject.Count > 0) ini.Set("connector", "eject", string.Join(",", this.Eject));
                ini.Set("connector", "Threshold", this.Threshold.ToString());
                ini.Set("connector", "ShipWeight", this.ShipWeight.ToString());
                ini.Set("connector", "auto", this.Auto.ToString().ToLowerInvariant());
                return ini.ToString();
            }
        }

        public class Assembler
        {
            public IMyAssembler Block;
            public List<string> BuildList = new List<string>();
            public int Min = 0;

            public Assembler(IMyAssembler block)
            {
                this.Block = block;
                if (block != null) ParseCustomData(getINI(block));
            }

            private void ParseCustomData(MyIni ini)
            {
                if (ini == null) return;

                this.BuildList = ParseCsvList(ini.Get("assembler", "buildList").ToString("").Trim());
                this.Min = Math.Max(0, ini.Get("assembler", "min").ToInt32(this.Min));
            }

            public string Save()
            {
                MyIni ini = new MyIni();
                if (this.BuildList.Count > 0) ini.Set("assembler", "buildList", string.Join(",", this.BuildList));
                ini.Set("assembler", "min", this.Min.ToString());
                return ini.ToString();
            }
        }
    }
}