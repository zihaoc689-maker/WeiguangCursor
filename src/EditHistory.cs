using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace Glow
{
    // Cursor/effect/profile edits only. Registry startup and update choices
    // remain separate. Continuous slider drags produce a single undo entry.
    internal sealed class EditHistory
    {
        const int Capacity=48;
        readonly List<Options> past=new List<Options>(),future=new List<Options>();
        Options last;
        WeakReference grouping;
        long at;
        internal bool CanUndo {get{return past.Count!=0;}}
        internal bool CanRedo {get{return future.Count!=0;}}
        internal Options Previous {get{return CanUndo?past[past.Count-1]:last;}}
        internal Options Initial {get;private set;}
        internal EditHistory(Options start){Initial=last=start.Clone();}
        internal void Record(Options live,object sender,long now)
        {
            if(sender==null||grouping?.Target!=sender||now-at>650){
                past.Add(last);
                if(past.Count>Capacity)past.RemoveAt(0);
            }
            at=now;grouping=sender==null?null:new WeakReference(sender);
            future.Clear();last=live.Clone();
        }
        internal Options Step(bool redo)
        {
            var from=redo?future:past;var to=redo?past:future;
            if(from.Count==0)return null;
            to.Add(last);last=from[from.Count-1];from.RemoveAt(from.Count-1);
            grouping=null;return last.Clone();
        }
    }
    internal sealed partial class Session
    {
        internal readonly EditHistory History;
        bool restoring;
        internal void Step(bool redo)
        {
            var value=History.Step(redo);if(value==null)return;
            restoring=true;
            try{
                S=value;Live=value;manualFor=null;filter.Reset();
                Edited();Desk?.SettingsUpdated(false);Desk?.Info(redo?"已重做":"已撤销");
            }finally{restoring=false;}
        }
    }
}
