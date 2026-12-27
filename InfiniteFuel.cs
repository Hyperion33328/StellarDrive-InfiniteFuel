using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Ships.Interface.Services;
using Ships.Cables.Model;
using UnityEngine;
using Group = Ships.Cables.Fluids.FluidGroupServerState;
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using MelonLoader;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;

[assembly: MelonInfo(typeof(StellarFuel.Mod), "StellarDrive Infinite Fuel", "0.2.0", "Hyperion33328")]
namespace StellarFuel {
 public sealed class Mod : MelonMod {
    private static uint oxygen, ethanol;
    private static bool enabled;
    private bool ready;
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();

    public override void OnInitializeMelon() {
        try {
            var items = Type.GetType("Items.Model.ItemsConstants, Items.Model", true);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            oxygen = (uint)items.GetField("OxygenItemId",flags).GetValue(null);
            ethanol = (uint)items.GetField("EthanolItemId",flags).GetValue(null);
            if (oxygen == 0 || ethanol == 0 || oxygen == ethanol)
                throw new InvalidOperationException("Invalid fuel identifiers");
            var container = Type.GetType("Ships.Cables.Fluids.FluidGroupServerState+PartFluidContainer, Ships", true);
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (container.GetField("_part",fields).FieldType != typeof(StatefulPart) ||
                container.GetField("_fluidItemId",fields).FieldType != typeof(uint) ||
                container.GetField("_fluidQuantity",fields).FieldType != typeof(float))
                throw new InvalidOperationException("Changed container layout");
            var commit = container.GetMethod("CommitChanges", fields, null, new Type[]{typeof(float)}, null);
            if (commit == null) throw new MissingMethodException("CommitChanges");
            HarmonyInstance.Patch(commit, prefix: new HarmonyMethod(typeof(Mod).GetMethod("Refill",flags)));
            ready = enabled = true;
            try {
                var tracker = Type.GetType("Ships.Cables.Fluids.FluidsServerTracker, Ships",true);
                HarmonyInstance.Patch(typeof(Group).GetMethod("RebuildFluidContainersState"),
                    postfix:new HarmonyMethod(typeof(Mod).GetMethod("Record",flags)));
                HarmonyInstance.Patch(tracker.GetMethod("UpdateFluidsContainers", fields),
                    prefix:new HarmonyMethod(typeof(Mod).GetMethod("Scan",flags)));
                linked = true;
            } catch(Exception ex){ Fail(ex); }
            if(linked)Flash("F7  Controls     F8  Toggle");
            MelonLogger.Msg("Infinite Fuel ON | F8 toggles | Oxygen " + oxygen + " / Ethanol " + ethanol);
        } catch(Exception ex) {
            MelonLogger.Error("Infinite Fuel disabled: " + ex);
        }
    }
    // Harmony uses three underscores before the field's own leading underscore.
    private static void Refill(StatefulPart ____part, uint ____fluidItemId, ref float ____fluidQuantity) {
        if (!enabled || (____fluidItemId != oxygen && ____fluidItemId != ethanol) || ____part == null) return;
        var tank = ____part.State as FluidTankState;
        if (tank == null || (tank.FluidItemId != ____fluidItemId && !(____fluidQuantity > 0f))) return;
        ____fluidQuantity = tank.FluidCapacity;
    }
    // Each cached entry lives only as long as its in-game fluid group.
    class Ports {
        public List<ulong> engines=new List<ulong>(), bridges=new List<ulong>();
        public int tanks;
        public string label;
        public bool other;
    }
    static readonly ConditionalWeakTable<Group,Ports> ports=new ConditionalWeakTable<Group,Ports>();
    static bool linked, automatic=true, panel;
    static long nextScan, lastScan, until;
    static long Now { get {return DateTime.UtcNow.Ticks/10000;} }
    static string notice="";
    static void Flash(string s){notice=s; until=Now+3500;}
    static void Fail(Exception e){
        linked=false;
        Flash("Auto-fill unavailable. Check Latest.log");
        MelonLogger.Error("Auto-fill stopped; tank refill remains available. "+e);
    }
    static void Record(Group __instance, ConnectionGroup __0, IShipsServerProvider ____ships){
        if(!linked)return;
        try {
            var info=new Ports();
            var seen=new HashSet<ulong>();
            foreach(var key in __0.Sockets.Keys){
                var ship=____ships.GetShipState(key.EntityId);
                StatefulPart part;
                if(ship==null || !ship.TryGetStatefulPart(key.Socket.PartId,out part) || part==null)continue;
                ulong id=((ulong)key.EntityId<<16)|key.Socket.PartId;
                int slot=key.Socket.SocketId;
                if(part.State is FluidTankState){
                    if(seen.Add(id)){
                        if(info.tanks++==0)info.label="Ship "+key.EntityId+"   /   Tank "+key.Socket.PartId;
                    }
                }else if(part.State is ChemicalThrusterState && slot<=1)info.engines.Add(id*2+(uint)slot);
                else if((part.State is FluidValveState || part.State is FluidPumpState) && (slot==2||slot==3))
                    info.bridges.Add(id*2+(uint)(slot-2));
                else info.other=true;
            }
            ports.Remove(__instance);
            ports.Add(__instance,info);
        } catch(Exception e){Fail(e);}
    }
    // Equal fuel on either side of a valve/pump, opposite fuels on a thruster.
    // The graph identifies the supply only. The game still handles actual flow.
    class Line {
        public Group g;
        public Ports p;
        public uint key;
        public int side=-1;
        public bool paired, conflict;
        public List<KeyValuePair<Line,int>> edges=new List<KeyValuePair<Line,int>>();
        public void Join(Line b,int flip){
            edges.Add(new KeyValuePair<Line,int>(b,flip));
            b.edges.Add(new KeyValuePair<Line,int>(this,flip));
            if(flip==1)paired=b.paired=true;
        }
    }
    static void Connect(Dictionary<ulong,Line> slots,int flip){
        foreach(var s in slots){
            Line b;
            if((s.Key&1)==0 && slots.TryGetValue(s.Key+1,out b))s.Value.Join(b,flip);
        }
    }
    static List<Line> lines=new List<Line>();
    static int selected;
    static Group requested;
    static uint choice;
    static void Scan(Dictionary<uint,Group> ____fluidGroupStates){
        if(!linked || Now<nextScan)return;
        nextScan=Now+500;
        try {
            var engines=new Dictionary<ulong,Line>();
            var bridges=new Dictionary<ulong,Line>();
            var all=new List<Line>();
            var visible=new List<Line>();
            foreach(var item in ____fluidGroupStates){
                Ports p;
                if(!ports.TryGetValue(item.Value,out p))continue;
                var l=new Line{g=item.Value,p=p,key=item.Key};
                all.Add(l);
                if(p.tanks>0)visible.Add(l);
                foreach(var k in p.engines)engines[k]=l;
                foreach(var k in p.bridges)bridges[k]=l;
            }
            Connect(engines,1); Connect(bridges,0);
            foreach(var l in all)if(l.side<0)Solve(l);
            requested=null;
            visible.Sort((a,b)=>a.key.CompareTo(b.key));
            lines=visible;
            if(selected>=lines.Count)selected=0;
            lastScan=Now;
        } catch(Exception e){Fail(e);}
    }
    static void Solve(Line root){
        var component=new List<Line>{root};
        root.side=0;
        int anchor=-1, sources=0, mask=0;
        bool bad=false,pair=false,other=false,manual=false;
        for(int i=0;i<component.Count;i++){
            var n=component[i];
            pair|=n.paired;
            other|=n.p.other;
            if(n.p.tanks>0)mask|=1<<n.side;
            uint f=n.g.FluidItemId;
            if(f==0 && n.g.InitialTotalFluid>0)bad=true;
            if(f==0 && n.g==requested && n.p.tanks>0){ f=choice;manual=true; }
            if(f!=0){
                if(f!=oxygen && f!=ethanol)bad=true;
                int a=(f==oxygen?0:1)^n.side;
                if(anchor>=0 && anchor!=a)bad=true;
                anchor=a; sources|=1<<n.side;
            }
            foreach(var edge in n.edges){
                int need=n.side^edge.Value;
                if(edge.Key.side<0){edge.Key.side=need;component.Add(edge.Key);}
                else if(edge.Key.side!=need)bad=true;
            }
        }
        if(bad){
            foreach(var n in component)n.conflict=true;
            if(manual)Flash("Skipped: conflicting lines or other fluid");
            return;
        }
        if(!enabled)return;
        bool canAuto=automatic && !other && ((pair && (mask|sources)==3) || (!pair && anchor>=0));
        if(anchor<0)anchor=0;
        foreach(var n in component){
            if(n.p.tanks==0 || n.g.InitialTotalFluid>0)continue;
            // A depleted group can retain the original ID even after its tank clears.
            if(n.g.FluidItemId!=0){
                if(automatic && n.g.Available<=0 && n.g.FluidCapacity>0)
                    n.g.AddFluid(n.g.FluidItemId,Math.Min(1f,n.g.FluidCapacity));
                continue;
            }
            bool explicitFill=manual && n.g==requested;
            if(!explicitFill && !canAuto)continue;
            // Add a starter amount before normal pressure balancing. Only the
            // tank CommitChanges patch tops it off. Never feed an empty pipe alone.
            float amount=Math.Min(1f,n.g.FluidCapacity);
            if(!(amount>0))continue;
            uint id=(n.side^anchor)==0?oxygen:ethanol;
            n.g.AddFluid(id,amount);
            Flash((explicitFill?"Filled ":"Auto-filled ")+n.p.label+"   "+Fuel(id));
        }
    }
    static string Fuel(uint f){return f==0?"Empty":f==oxygen?"Oxygen":f==ethanol?"Ethanol":"Other fluid";}
    static bool Fresh { get{return linked && Now-lastScan<2000 && lines.Count>0;} }
    static bool[] held=new bool[256];
    static bool Tap(int k,bool focus){
        bool d=focus && GetAsyncKeyState(k)<0;
        bool hit=d&&!held[k];held[k]=d;return hit;
    }
    public override void OnUpdate(){
        if(!ready)return;
        var w=GetActiveWindow();
        bool focus=w!=IntPtr.Zero && w==GetForegroundWindow();
        if(Tap(0x77,focus)){
            enabled=!enabled;requested=null;
            MelonLogger.Msg("Infinite Fuel "+(enabled?"ON":"OFF"));
            Flash(enabled?"Refill enabled":"Normal consumption");
        }
        if(Tap(0x76,focus)){panel=!panel;requested=null;}
        if(!panel)return;
        if(Tap(0x75,focus)){automatic=!automatic;Flash(automatic?"Auto-fill enabled":"Auto-fill disabled");}
        bool back=Tap(37,focus),forward=Tap(39,focus);
        bool o=Tap(79,focus),e=Tap(69,focus);
        if(!Fresh)return;
        if(back||forward)selected=(selected+(forward?1:-1)+lines.Count)%lines.Count;
        if(enabled && (o!=e) && GetAsyncKeyState(17)<0){
            var line=lines[selected];
            if(line.g.FluidItemId!=0 || line.conflict){Flash("Skipped: occupied or conflicting line");return;}
            requested=line.g;choice=o?oxygen:ethanol;nextScan=0;
        }
    }
    public override void OnGUI(){
        if(!ready || (!panel && Now>=until))return;
        float x=Math.Max(8,Screen.width-358);
        var color=GUI.color;int depth=GUI.depth;
        try{
            GUI.depth=-500;
            GUI.color=new Color(1,1,1,1);
            GUI.Box(new Rect(x,74,338,panel?202:62),"");
            GUI.color=enabled?new Color(.47f,1f,.92f,1f):new Color(1f,.75f,.42f,1f);
            GUI.Label(new Rect(x+14,82,316,22),"HYPERION    /    INFINITE FUEL        "+(enabled?"ON":"OFF"));
            GUI.color=new Color(1,1,1,1);
            if(!panel){GUI.Label(new Rect(x+14,105,320,22),notice);return;}
            GUI.Label(new Rect(x+14,108,315,22),"F8   Refill       F6   Auto-fill  "+(!linked?"N/A":automatic?"ON":"OFF")+"       F7   Hide");
            if(Fresh){
                var n=lines[selected];
                GUI.Label(new Rect(x+14,142,315,22),"<  "+(selected+1)+" / "+lines.Count+"  >     "+n.p.label);
                GUI.Label(new Rect(x+14,165,315,22),Fuel(n.g.FluidItemId)+"   "+(n.g.FluidCapacity>0?(n.g.InitialTotalFluid/n.g.FluidCapacity).ToString("P0"):"--")+"   |   "+n.p.tanks+" tank(s)"+(n.conflict?"   |   Check pipes":""));
                GUI.Label(new Rect(x+14,191,315,22),"Left / Right   Select connected line");
                GUI.Label(new Rect(x+14,213,315,22),"Ctrl+O   Oxygen       Ctrl+E   Ethanol");
            }else GUI.Label(new Rect(x+14,144,320,22),linked?"Waiting for a connected tank...":"Auto-fill unavailable. Check Latest.log");
            if(Now<until)GUI.Label(new Rect(x+14,246,320,22),notice);
        }finally{GUI.color=color;GUI.depth=depth;}
    }
 }
}
