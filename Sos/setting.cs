// <mdk sortorder="1" />
using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI.Ingame;
using Sandbox.ModAPI.Interfaces;
using SpaceEngineers.Game.ModAPI.Ingame;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using VRage;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Ingame.Utilities;
using VRage.Game.ObjectBuilders.Definitions;
using VRage.GameServices;
using VRageMath;

namespace IngameScript
{
    public partial class Program : MyGridProgram
    {
        public enum ShipType
        {
            Ship,
            Station,
            Carrier,
            Tank
        }
        public enum LoadCategory
        {
            Exact,
            Ammo,
            Ore,
            Component,
            Tools,
            Ingot,
            Misc
        }

        public class LoadRule
        {
            public LoadCategory Category;
            public item ExactItem;       // valorizzato solo per Exact
            public MyFixedPoint Amount;
            public LoadRule(LoadCategory category, MyFixedPoint amount, item exactItem = null)
            {
                this.Category = category;
                if (amount < 0) throw new Exception("amount cant be negative " + amount + ".");
                this.Amount = amount;
                if ((category == LoadCategory.Exact) && (exactItem == null)) throw new ArgumentNullException("exactItem cant be null");
                this.ExactItem = exactItem;
            }
        }
        public string[] itemTypes = new string[] { "ammo", "ore", "component", "tools", "ingot", "misc" };
        public class Setting
        {
            //cargo
            public List<LoadRule> loadingList = new List<LoadRule>();
            public List<IMyFunctionalBlock> fillTrigger = new List<IMyFunctionalBlock>();
            public List<IMyFunctionalBlock> NotFillTrigger = new List<IMyFunctionalBlock>();
            public ushort fillThreshold = 100;
            //docking
            public ShipType type = ShipType.Ship;
            public List<string> supply = null;
            public bool battery = true;
            public bool thrust = true;
            public List<IMyFunctionalBlock> dockingTrigger = new List<IMyFunctionalBlock>();
            public List<IMyFunctionalBlock> undockingTrigger = new List<IMyFunctionalBlock>();
            public bool empty = false;
            public bool fillH2 = true;
            public List<IMyShipConnector> connectors = new List<IMyShipConnector>();
            //*********************************************************** contructor
            public static IMyTerminalBlock Block = null;
            public Setting(IMyTerminalBlock block)
            {
                Setting.Block = block;
                ParseCustomData(getINI(block));
            }
            private void ParseCustomData(MyIni ini)
            {
                if (ini != null)
                {
                    //loading list
                    this.setLoadingList(ini.Get("cargo", "load").ToString().Trim());

                    //fill trigger
                    this.setFillTrigger(ini.Get("cargo", "fillTrigger").ToString().Trim());
                    //fill threshold
                    int threshold = ini.Get("cargo", "fillThreshold").ToUInt16(this.fillThreshold);
                    this.fillThreshold = (ushort)Math.Max(0, Math.Min(100, threshold));
                    //************** docking setting
                    // **shipType**: tipo di nave. decide quale nave ha la priorità e su cosa
                    this.setShiptype(ini.Get("docking", "shipType").ToString().Trim());

                    //**supply**: nome della griglia da cui rifornirsi in caso la nave sia tank
                    this.setSupply(ini.Get("docking", "supply").ToString().Trim());
                    //**battery**: se true, la nave carica la batteria quando si collega
                    this.battery = ini.Get("docking", "battery").ToBoolean(this.battery);
                    //**thrust**: se true, la nave spegne i propulsori quando si collega
                    this.thrust = ini.Get("docking", "thrust").ToBoolean(this.thrust);
                    //**empty**: se true, la nave svuota l'inventario quando si collega
                    this.empty = ini.Get("docking", "empty").ToBoolean(this.empty);
                    //**fillH2**: se true, la nave carica i serbatoli di idrogeno quando si collega
                    this.fillH2 = ini.Get("docking", "fillH2").ToBoolean(this.fillH2);
                    //**block**: blocco da attivare o disattivare con n{nome} quando si collega
                    this.setDockingTrigger(ini.Get("docking", "block").ToString().Trim());
                    //**connector**: connettore da controllare. per default 'all' che controlla tutti i connettori. 
                    // con valore n{nome} aggiunge tutti tranne nome. 
                    // con valori {nome} controlla solo quei valori.
                    this.setConnector(ini.Get("docking", "connector").ToString("all").Trim());
                }
            }
            public string Save()
            {
                MyIni ini = new MyIni();
                if (this.loadingList.Count>0) ini.Set("cargo", "load", string.Join(",", this.loadingList.Select(rule =>
                    (rule.Category == LoadCategory.Exact
                        ?  rule.ExactItem.Type.SubtypeId
                        : rule.Category.ToString()).ToLowerInvariant()
                    + ":" + rule.Amount.ToIntSafe().ToString())));
                if (this.fillTrigger.Count>0 || this.NotFillTrigger.Count>0) ini.Set("cargo", "fillTrigger",
                    string.Join(",", FormatBlocks(this.fillTrigger, false).Concat(FormatBlocks(this.NotFillTrigger, true))));
                ini.Set("cargo", "fillThreshold", this.fillThreshold.ToString());

                ini.Set("docking", "shipType", this.type.ToString().ToLowerInvariant());
                if (this.supply!=null) ini.Set("docking", "supply", string.Join(",", (this.supply )
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Select(name => "{" + name + "}")));
                ini.Set("docking", "battery", this.battery.ToString().ToLowerInvariant());
                ini.Set("docking", "thrust", this.thrust.ToString().ToLowerInvariant());
                if (this.dockingTrigger.Count>0 || this.undockingTrigger.Count>0) ini.Set("docking", "block",
                    string.Join(",", FormatBlocks(this.dockingTrigger, false).Concat(FormatBlocks(this.undockingTrigger, true))));
                ini.Set("docking", "empty", this.empty.ToString().ToLowerInvariant());
                ini.Set("docking", "fillH2", this.fillH2.ToString().ToLowerInvariant());
                if (this.connectors.Count>0) ini.Set("docking", "connector", string.Join(",", (this.connectors ?? new List<IMyShipConnector>())
                    .Where(connector => connector != null && !string.IsNullOrWhiteSpace(connector.CustomName))
                    .Select(connector => "{" + connector.CustomName + "}")));
                
                return ini.ToString();
            }
            private static IEnumerable<string> FormatBlocks(IEnumerable<IMyFunctionalBlock> blocks, bool negate)
            {
                return (blocks ?? Enumerable.Empty<IMyFunctionalBlock>())
                    .Where(block => block != null && !string.IsNullOrWhiteSpace(block.CustomName))
                    .Select(block => (negate ? "n" : "") + "{" + block.CustomName + "}");
            }
            public bool Set(string name, string value)
            {
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrEmpty(value)) return false;
                bool b;
                switch (name)
                {
                    case "load": setLoadingList(value.Trim()); break;
                    case "fillTrigger": setFillTrigger(value.Trim()); break;
                    case "fillThreshold":
                        int v;
                        if (!int.TryParse(value.Trim(), out v)) L.Error("Fail to parse int '" + value + "'");
                        else
                            this.fillThreshold = (ushort)Math.Max(0, Math.Min(100, v));
                        break;
                    case "shipType": setShiptype(value.Trim()); break;
                    case "supply": setSupply(value.Trim()); break;
                    case "battery":
                        b = bool.TryParse(value.Trim(), out b) ? b : this.battery;
                        this.battery = b;
                        break;
                    case "thrust":
                        b = bool.TryParse(value.Trim(), out b) ? b : this.thrust;
                        this.thrust = b;
                        break;
                    case "empty":
                        b = bool.TryParse(value.Trim(), out b) ? b : this.empty;
                        this.empty = b;
                        break;
                    case "fillH2":
                        b = bool.TryParse(value.Trim(), out b) ? b : this.fillH2;
                        this.fillH2 = b;
                        break;
                    case "block": this.setDockingTrigger(value.Trim()); break;
                    case "connector": setConnector(value.Trim()); break;


                    default: L.Error("Parameter not recognized: " + name + "."); return false;
                }
                return true;
            }
            private void setLoadingList(string data)
            {
                string[] load = data.Split(',');
                this.loadingList.Clear();
                foreach (string it in load)
                {
                    string[] itemData = it.Trim().Split(':');
                    if (itemData.Length == 2)
                    {
                        int amount = 0;
                        if (!int.TryParse(itemData[1].Trim(), out amount))
                        {
                            L.Error("Invalid amount for item: " + amount + ".");
                            continue;
                        }
                        else
                        {
                            if (amount <= 0)
                            {
                                L.Error("Invalid amount for item: " + amount + ".");
                                continue;
                            }
                        }
                        item i = null;
                        LoadCategory c;
                        switch (itemData[0].Trim().ToLower())
                        {

                            case "ammo": c = LoadCategory.Ammo; break;
                            case "ore": c = LoadCategory.Ore; break;
                            case "component": c = LoadCategory.Component; break;
                            case "tools": c = LoadCategory.Tools; break;
                            case "ingot": c = LoadCategory.Ingot; break;
                            case "misc": c = LoadCategory.Misc; break;
                            default:
                                c = LoadCategory.Exact;
                                try
                                {
                                    i = item.Make(itemData[0].Trim(), amount);

                                }
                                catch (Exception e)
                                {
                                    L.Error("invalid item type: " + itemData[0].Trim() + ", error: " + e);
                                    continue;
                                }
                                break;
                        }

                        this.loadingList.Add(new LoadRule(c, (int)amount, i));
                    }
                    else L.Error("invalid item data: "+data+".");
                }


            }
            private void setFillTrigger(string data)
            {
                string[] fill = data.Split(',');
                this.fillTrigger.Clear();
                this.NotFillTrigger.Clear();

                foreach (string it in fill)
                {
                    if (!string.IsNullOrWhiteSpace(it))
                    {
                        string name = "";
                        bool negate = parseBraces(it.Trim(), out name);
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            List<IMyFunctionalBlock> temp = getBlockOrGroups(name).OfType<IMyFunctionalBlock>().ToList();
                            if (temp != null)
                            {
                                if (negate) this.NotFillTrigger.AddRange(temp);
                                else this.fillTrigger.AddRange(temp);
                            }
                        }
                    }
                }

            }
            private void setShiptype(string data)
            {

                if (!string.IsNullOrWhiteSpace(data))
                {
                    switch (data)
                    {
                        case "tank": // tank
                            this.type = ShipType.Tank;
                            break;
                        case "ship": // ship
                            this.type = ShipType.Ship;
                            break;
                        case "station": // station
                            this.type = ShipType.Station;
                            break;
                        case "carrier": // carrier
                            this.type = ShipType.Carrier;
                            break;
                        default:
                            L.Error("Unknown ship type: " + data);
                            break;
                    }
                }
            }
            private void setSupply(string data)
            {
                this.supply?.Clear();
                if (!string.IsNullOrWhiteSpace(data))
                {
                    string[] supplyArray = data.Split(',');
                    //lista di griglie
                    List<string> supplyList = new List<string>();
                    foreach (string item in supplyArray)
                    {
                        string name = "";
                        parseBraces(item, out name);
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            supplyList.Add(name);
                        }
                    }
                    if (supplyList.Count > 0) this.supply = supplyList;


                }
            }
            private void setDockingTrigger(string data)
            {
                this.dockingTrigger.Clear();
                this.undockingTrigger.Clear();
                if (!string.IsNullOrWhiteSpace(data))
                {
                    string[] blockarr = data.Split(',');
                    foreach (string b in blockarr)
                    {
                        string name;
                        bool n = parseBraces(b, out name);
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            if (n)
                            {
                                this.undockingTrigger.AddRange(getBlockOrGroups(name)?.OfType<IMyFunctionalBlock>().ToList() ?? new List<IMyFunctionalBlock>());
                            }
                            else
                            {
                                this.dockingTrigger.AddRange(getBlockOrGroups(name)?.OfType<IMyFunctionalBlock>().ToList() ?? new List<IMyFunctionalBlock>());
                            }
                        }
                    }


                }
            }
            private void setConnector(string data)
            {
                bool all = false;
                if (data == "all") all = true;
                else
                {// lista di blocchi da controllare
                    string[] names = data.Split(',');

                    List<IMyShipConnector> temp = new List<IMyShipConnector>();
                    bool? negative = null;
                    for (int i = 0; i < names.Length && !all; i++)
                    {
                        string name;
                        bool n = parseBraces(names[i], out name);
                        //negatine non è inizializzato
                        if (negative == null) negative = n;
                        if (negative != n)
                        {//se trova un negativo e un positivo all diventa true
                            all = true;
                            break;
                        }
                        if (!string.IsNullOrWhiteSpace(name)) temp.AddRange(getBlockOrGroups(name)?.OfType<IMyShipConnector>().ToList() ?? new List<IMyShipConnector>());
                    }
                    if (!all && temp.Count > 0)
                    {
                        if (negative == true)
                        {
                            excludelist = temp.Select(c => c.EntityId).ToHashSet();
                            MyGTS.GetBlocksOfType<IMyShipConnector>(this.connectors, exclude);
                        }
                        else this.connectors = temp;
                    }

                }
                if (all)
                {
                    List<IMyTerminalBlock> connectors = new List<IMyTerminalBlock>();
                    MyGTS.GetBlocksOfType<IMyShipConnector>(connectors, b => b.CubeGrid.EntityId == Setting.Block.CubeGrid.EntityId);
                    this.connectors = connectors.OfType<IMyShipConnector>().ToList();
                }
            }
        }
        static HashSet<long> excludelist = new HashSet<long>();
        /**
        * exclude blocks that are not in the same grid and is not in excludelist
        * @param IMyTerminalBlock block block to check
        * @return bool
        */
        static public bool exclude(IMyTerminalBlock block)
        {
            if (block.CubeGrid == null ||
                block.CubeGrid.EntityId != Setting.Block.CubeGrid.EntityId)
                return false;

            return !excludelist.Contains(block.EntityId);
        }
    }
}
