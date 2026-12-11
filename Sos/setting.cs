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
        public string[] itemTypes = new string[] { "ammo", "ore", "component", "tools", "ingot", "misc" };
        public class Setting
        {
            //cargo
            public List<item> loadingList = new List<item>();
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
                    this.setLoadingList(ini.Get("cargo", "loadingList").ToString().Trim());

                    //fill trigger
                    this.setFillTrigger(ini.Get("cargo", "fillTrigger").ToString().Trim());
                    //fill threshold
                    int threshold = ini.Get("cargo", "threshold").ToUInt16(this.fillThreshold);
                    this.fillThreshold = (ushort)Math.Max(0, Math.Min(100, threshold));
                    //************** docking setting
                    // **shipType**: tipo di nave. decide quale nave ha la priorità e su cosa
                    this.setShiptype(ini.Get("docking", "shipType").ToString().Trim());

                    //**supply**: nome della griglia da cui rifornirsi in caso la nave sia tank
                    this.setSupply(ini.Get("docking", "").ToString().Trim());
                    //**battery**: se true, la nave carica la batteria quando si collega
                    this.battery = ini.Get("docking", "battery").ToBoolean(this.battery);
                    //**thrust**: se true, la nave spegne i propulsori quando si collega
                    this.thrust = ini.Get("docking", "thrust").ToBoolean(this.thrust);
                    //**empty**: se true, la nave svuota l'inventario quando si collega
                    this.empty = ini.Get("docking", "empty").ToBoolean(this.empty);
                    //**fillH2**: se true, la nave carica i serbatoli di idrogeno quando si collega
                    this.fillH2 = ini.Get("docking", "fillH2").ToBoolean(this.fillH2);
                    //**block**: blocco da attivare o disattivare con n{nome} quando si collega
                    this.setDockingTrigger( ini.Get("docking", "block").ToString().Trim());
                    //**connector**: connettore da controllare. per default 'all' che controlla tutti i connettori. 
                    // con valore n{nome} aggiunge tutti tranne nome. 
                    // con valori {nome} controlla solo quei valori.
                    this.setConnector( ini.Get("docking", "connector").ToString("all").Trim());
                }
            }
            public bool Set(string name, string value)
            {
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrEmpty(value)) return false;
                bool b;
                switch (name)
                {
                    case "load": setLoadingList(value.Trim()); break;
                    case "fillTrigger": setFillTrigger(value.Trim()); break;
                    case "fillT":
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


                    default: L.Error("Parameter not recognized: " + name + "."); break;
                }
                return true;
            }
            /*
            //docking
            public List<string> supply = null;
            public bool battery = true;
            public bool thrust = true;
            public List<IMyFunctionalBlock> dockingTrigger = new List<IMyFunctionalBlock>();
            public List<IMyFunctionalBlock> undockingTrigger = new List<IMyFunctionalBlock>();
            public bool empty = false;
            public bool fillH2 = true;
            public List<IMyShipConnector> connectors = new List<IMyShipConnector>();*/
            private void setLoadingList(string data)
            {
                string[] load = data.Split(',');
                List<item> result = new List<item>();
                if (load.Length > 0)
                {
                    foreach (string it in load)
                    {
                        string[] itemData = it.Trim().Split(':');
                        if (itemData.Length == 2)
                        {
                            this.loadingList.Add(item.Make(itemData[0], int.Parse(itemData[1])));
                        }
                    }
                }
                else
                {
                    string[] itemData = data.Split(':');
                    if (itemData.Length == 2)
                    {
                        this.loadingList.Add(item.Make(itemData[0], int.Parse(itemData[1])));
                    }
                }
            }
            private void setFillTrigger(string data)
            {
                string[] fill = data.Split(',');
                this.fillTrigger.Clear();
                this.NotFillTrigger.Clear();
                if (fill.Length > 0)
                {
                    foreach (string it in fill)
                    {
                        if (string.IsNullOrWhiteSpace(it))
                        {
                            string name = "";
                            bool negate = parseBraces(it.Trim(), out name);
                            if (string.IsNullOrWhiteSpace(name))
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
                else
                {
                    string name = "";
                    bool n = parseBraces(data, out name);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        List<IMyFunctionalBlock> temp = getBlockOrGroups(name).OfType<IMyFunctionalBlock>().ToList();
                        if (temp != null)
                        {
                            if (n)
                            {

                                this.NotFillTrigger.AddRange(temp);
                            }
                            else
                            {

                                this.fillTrigger.AddRange(temp);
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
                if (string.IsNullOrWhiteSpace(data))
                {
                    string[] supplyArray = data.Split(',');
                    if (supplyArray.Length > 0)
                    {//lista di griglie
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
                    else
                    {
                        //una solo griglia
                        string name = "";
                        bool n = parseBraces(data, out name);
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            this.supply = new List<string>() { name };
                        }
                    }
                }
            }
            private void setDockingTrigger(string data)
            {
                if (!string.IsNullOrWhiteSpace(data))
                {
                    string[] blockarr = data.Split(',');
                    if (blockarr.Length > 0)
                    {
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
                    else
                    {
                        string temp = "";
                        bool n = parseBraces(data, out temp);
                        if (!string.IsNullOrWhiteSpace(temp))
                        {
                            if (n)
                            {
                                this.undockingTrigger.AddRange(getBlockOrGroups(temp)?.OfType<IMyFunctionalBlock>().ToList() ?? new List<IMyFunctionalBlock>());
                            }
                            else
                            {
                                this.undockingTrigger.AddRange(getBlockOrGroups(temp)?.OfType<IMyFunctionalBlock>().ToList() ?? new List<IMyFunctionalBlock>());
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
                        if (names.Length > 0)// è un vettore
                        {
                            List<IMyShipConnector> temp = new List<IMyShipConnector>();
                            bool? negative = null;
                            for (int i = 0; i < names.Length && all; i++)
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
                                if (string.IsNullOrWhiteSpace(name)) temp.AddRange(getBlockOrGroups(name)?.OfType<IMyShipConnector>().ToList() ?? new List<IMyShipConnector>());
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
