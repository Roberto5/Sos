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
            const string prefix="[Sos]";
            List<IMyTerminalBlock> debugBlocks = new List<IMyTerminalBlock>();
            MyGTS.GetBlocksOfType(debugBlocks, block =>
                block.CustomName.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) >= 0);
            L = new Log(debugBlocks);
        }
        //globals
        static System.Action<String> mEcho;  // A pointer to the Echo method
        static IMyGridTerminalSystem MyGTS;  // A pointer to the grid terminal system
        public List<item> cargoItems = new List<item>();
        static Log L;
        public void Save()
        {
            
        }

        public void Main(string argument, UpdateType updateSource)
        {
            
        }
    }
}
