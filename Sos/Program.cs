// <mdk sortorder="0" />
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
        //**************************************************************** main

        public Program()
        {
            mEcho = Echo;
            MyGTS = GridTerminalSystem;
            Log.Echo = true;
            Log.blink = true;
            LogItem.dim = 20;
            const string prefix = "[Sos]";
            List<IMyTerminalBlock> debugBlocks = new List<IMyTerminalBlock>();
            MyGTS.GetBlocksOfType(debugBlocks, block =>
                block.CustomName.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) >= 0);
            L = new Log(debugBlocks);
            Settings = new Setting(Me);
            Me.CustomData = Settings.Save();
            PB = Me;
        }
        //globals
        static System.Action<String> mEcho;  // A pointer to the Echo method
        static IMyGridTerminalSystem MyGTS;  // A pointer to the grid terminal system
        static IMyProgrammableBlock PB;
        public List<item> cargoItems = new List<item>();
        static Log L;
        static Setting Settings;
        // Ordina per EntityId ed evita duplicati
        static Dictionary<long, GridHandler> ConnectedGrid = new Dictionary<long, GridHandler>();
        public void Save()
        {

        }

        public void Main(string argument, UpdateType updateSource)
        {
            // parse commands
            argument = argument.Trim();
            if (!string.IsNullOrEmpty(argument)) parsecommand(argument);
            // 
            L.Print();
        }
        public void parsecommand(string argument)
        {
            int s = argument.IndexOf(' ');
            string command = "";
            string value = "";
            if (s < 0)
            {//comando senza valore
                command = argument;
            }
            else
            {
                command = argument.Substring(0, s);
                value = argument.Substring(s + 1);
            }
            switch (command.ToLower())
            {
                case "set":
                    s = value.IndexOf(":");
                    if (s < 0) L.Error("syntax error, use set key:value");
                    else
                    {
                        string key = value.Substring(0, s);
                        string v = value.Substring(s + 1);
                        if (Settings.Set(key, v)) Me.CustomData = Settings.Save();
                    }
                    break;
                default:
                    L.Error("unknow command " + command);
                    break;
            }
        }
    }
}
