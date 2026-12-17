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
        public class Container : IComparable<Container>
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
            public bool Contains(string item)
            {
                return this.Type?.Contains(item) ?? false;
            }
            public int CompareTo(Container other)
            {
                if (other == null) return 1;

                // 1. Confronta la Priorità (Ordine Decrescente: Alta -> Bassa)
                // Usiamo 'other' rispetto a 'this' per invertire l'ordine naturale
                int priorityComparison = other.Priority.CompareTo(this.Priority);

                if (priorityComparison != 0)
                {
                    return priorityComparison;
                }

                // 2. Se la priorità è uguale, confronta l'ID per garantire l'unicità
                // Questo evita che il SortedSet scarti container con stessa priorità ma ID diverso
                return this.Block.EntityId.CompareTo(other.Block.EntityId);
            }
        }

        /*public class RefineryRate
        {
            public readonly float OrePerSecond;
            public readonly Dictionary<string, float> IngotsPerSecond;

            public RefineryRate(float orePerSecond, Dictionary<string, float> ingotsPerSecond)
            {
                this.OrePerSecond = orePerSecond;
                this.IngotsPerSecond = ingotsPerSecond;
            }
        }
        struct RefineRate
        {
            string ore;
            float rate;
        }*/
        public class Refinery
        {
            public static readonly Dictionary<string, float> RefiningRates = new Dictionary<string, float>()
            {
                { "Stone", 130f },
                { "Iron", 26f },
                { "scrap", 32.5f },
                { "Nickel", 1.969697f },
                { "cobalt", 0.433333f },
                { "Magnesium", 2.6f },
                { "Silicon", 2.166667f },
                { "Silver",1.3f},
                { "Gold", 3.25f },
                { "Platinum", 0.433333f },
                { "Uranium", 0.325f }
            };
            // secondi di raffinazione
            public const int RefineTime = 60;
            public const int maxslot = 10;
            /*public static readonly Dictionary<string, RefineryRate> RefiningRates =
                new Dictionary<string, RefineryRate>(StringComparer.OrdinalIgnoreCase)
                {
                    { "Stone", new RefineryRate(130f, new Dictionary<string, float>
                        {
                            { "Stone", 1.82f }, { "Iron", 3.9f }, { "Nickel", 0.312f }, { "Silicon", 0.52f }
                        })
                    },
                    { "Iron", new RefineryRate(26f, new Dictionary<string, float> { { "Iron", 18.2f } }) },
                    { "Scrap", new RefineryRate(32.5f, new Dictionary<string, float> { { "Iron", 26f } }) },
                    { "Nickel", new RefineryRate(1.969697f, new Dictionary<string, float> { { "Nickel", 0.787879f } }) },
                    { "Cobalt", new RefineryRate(0.433333f, new Dictionary<string, float> { { "Cobalt", 0.13f } }) },
                    { "Magnesium", new RefineryRate(2.6f, new Dictionary<string, float> { { "Magnesium", 0.0182f } }) },
                    { "Silicon", new RefineryRate(2.166667f, new Dictionary<string, float> { { "Silicon", 1.516667f } }) },
                    { "Silver", new RefineryRate(1.3f, new Dictionary<string, float> { { "Silver", 0.13f } }) },
                    { "Gold", new RefineryRate(3.25f, new Dictionary<string, float> { { "Gold", 0.0325f } }) },
                    { "Platinum", new RefineryRate(0.433333f, new Dictionary<string, float> { { "Platinum", 0.002167f } }) },
                    { "Uranium", new RefineryRate(0.325f, new Dictionary<string, float> { { "Uranium", 0.00325f } }) }
                };*/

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
                if (block != null) this.isEmptyCustomData = !ParseCustomData(getINI(block));
            }

            private bool ParseCustomData(MyIni ini)
            {
                if (ini == null) return false;
                bool b = false;
                MyIniValue result = ini.Get("connector", "eject");
                b = b || result.IsEmpty;
                if (!result.IsEmpty) this.Eject = ParseCsvList(result.ToString("").Trim());
                result = ini.Get("connector", "Threshold");
                b = b || result.IsEmpty;
                this.Threshold = Math.Max(0, result.ToInt32(this.Threshold));
                result = ini.Get("connector", "ShipWeight");
                b = b || result.IsEmpty;
                int shipWeight = result.ToInt32(this.ShipWeight);
                this.ShipWeight = (ushort)Math.Max(0, Math.Min(100, shipWeight));
                result = ini.Get("connector", "auto");
                b = b || result.IsEmpty;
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