using System.Collections.Generic;

using ACE.Common;
using ACE.DatLoader.Entity;
using ACE.DatLoader.Entity.AnimationHooks;
using ACE.DatLoader.FileTypes;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    // Scripts, and what an animation frame or a script asks for.
    public partial class PhysicsObj
    {
        /// <summary>
        /// The kind of script that "play the default script" stands for. A client has it from the object's description.
        /// </summary>
        public PlayScript DefaultScript;

        /// <summary>
        /// How strong the default script is: the script table has scripts of one kind for several strengths.
        /// </summary>
        public float DefaultScriptIntensity;

        private ScriptManager scriptManager;
        private PhysicsScriptTable scriptTable;

        // retail: FPHook, a value that goes from one end to the other over a time.
        // Two kinds are the physics' own: the object's size, and the wait before a script that CallPES asks for.
        private struct TimedHook
        {
            public bool IsScale;
            public double Created;
            public double Time;
            public float Start;
            public float End;
            public uint ScriptId;
        }

        private List<TimedHook> timedHooks;

        // Scripts are for the eye and the ear: they are played in a client's world that has someone to tell of their hooks.
        private bool PlaysScripts => !World.IsServer && World.AnimationHookSink != null;

        /// <summary>
        /// Sets the table that names the script for each kind and strength, or takes it away with 0.
        /// </summary>
        public void SetScriptTableId(uint scriptTableId)
        {
            scriptTable = scriptTableId != 0 ? World.Data.GetScriptTable(scriptTableId) : null;
        }

        /// <summary>
        /// Plays a script of the dat, after the scripts that wait.
        /// </summary>
        /// <returns>True when the script will be played, and also for an object in no cell, which plays nothing.</returns>
        public bool PlayScript(uint scriptId)
        {
            if (CurCell == null)
                return true;

            return PlayScriptInternal(scriptId);
        }

        /// <summary>
        /// Plays the script that the object's script table has for a kind and a strength.
        /// </summary>
        /// <returns>True when the script will be played, and also for an object in no cell, which plays nothing.</returns>
        public bool PlayScript(PlayScript scriptType, float mod)
        {
            if (CurCell == null)
                return true;

            if (scriptTable == null)
                return false;

            return PlayScriptInternal(GetScriptId(scriptTable, scriptType, mod));
        }

        public bool PlayDefaultScript()
        {
            return PlayScript(DefaultScript, DefaultScriptIntensity);
        }

        // retail: play_default_script for the object that is attached at a part
        private bool PlayDefaultScript(uint partIndex)
        {
            if (Children == null)
                return false;

            for (var i = 0; i < Children.NumObjects; i++)
            {
                if ((uint)Children.PartNumbers[i] == partIndex && Children.Objects[i] != null)
                    return Children.Objects[i].PlayDefaultScript();
            }

            return false;
        }

        /// <summary>
        /// Plays a script after a random time of up to <paramref name="delta"/> seconds. Retail: CallPES.
        /// </summary>
        public void CallPes(uint scriptId, double delta)
        {
            if (delta < PhysicsGlobals.Epsilon)
            {
                if (CurCell != null)
                    PlayScriptInternal(scriptId);

                return;
            }

            if (!PlaysScripts)
                return;

            timedHooks ??= new List<TimedHook>();
            timedHooks.Add(new TimedHook { Created = PhysicsTimerCurrentTime, Time = ThreadSafeRandom.Next(0.0f, (float)delta), ScriptId = scriptId });
        }

        /// <summary>
        /// Changes the object's size over a time, or at once. The size goes on changing while the object is updated.
        /// </summary>
        // retail: CPhysicsObj::SetScale
        public void SetScale(float scale, double delta)
        {
            if (delta < PhysicsGlobals.Epsilon)
            {
                SetScaleStatic(scale);
                return;
            }

            timedHooks ??= new List<TimedHook>();
            timedHooks.Add(new TimedHook { IsScale = true, Created = PhysicsTimerCurrentTime, Time = delta, Start = Scale, End = scale });
        }

        // retail: the FPHooks in process_hooks, newest first
        private void ProcessTimedHooks()
        {
            for (var i = timedHooks.Count - 1; i >= 0; i--)
            {
                var hook = timedHooks[i];
                var elapsed = PhysicsTimerCurrentTime - hook.Created;

                // how far the value has come: 0 at its start, 1 at its end
                float fraction;

                if (elapsed > 0.0)
                    fraction = elapsed < hook.Time ? (float)(elapsed / hook.Time) : 1.0f;
                else
                    fraction = 0.0f;

                if (hook.IsScale)
                    SetScaleStatic((hook.End - hook.Start) * fraction + hook.Start);

                if (fraction != 1.0f)
                    continue;

                timedHooks.RemoveAt(i);

                if (!hook.IsScale && CurCell != null)
                    PlayScriptInternal(hook.ScriptId);
            }
        }

        private bool PlayScriptInternal(uint scriptId)
        {
            if (scriptId == 0 || !PlaysScripts)
                return false;

            scriptManager ??= new ScriptManager(this);

            return scriptManager.AddScript(scriptId);
        }

        // retail: PhysicsScriptTable::GetScript. The scripts of a kind are in the order of their strength: the first that is strong enough.
        private static uint GetScriptId(PhysicsScriptTable table, PlayScript scriptType, float mod)
        {
            if (!table.ScriptTable.TryGetValue((uint)scriptType, out var data))
                return 0;

            foreach (var script in data.Scripts)
            {
                if (mod <= script.Mod)
                    return script.ScriptId;
            }

            return 0;
        }

        /// <summary>
        /// Carries out what an animation frame or a script asks for. The physics does the end of an animation and the scripts,
        /// and in a client's world what changes the object itself. The rest is for a host that draws.
        /// </summary>
        internal void ExecuteHook(AnimationHook hook)
        {
            switch (hook.HookType)
            {
                case AnimationHookType.AnimationDone:
                    HookAnimDone();
                    break;

                case AnimationHookType.DefaultScript:
                    PlayDefaultScript();
                    break;

                case AnimationHookType.DefaultScriptPart when hook is DefaultScriptPartHook partHook:
                    PlayDefaultScript(partHook.PartIndex);
                    break;

                case AnimationHookType.CallPES when hook is CallPESHook callPesHook:
                    CallPes(callPesHook.PES, callPesHook.Pause);
                    break;

                // The hooks that change the object itself. A client's world carries them out, as retail does, and does not pass them on.
                // A server's world leaves them alone, as today's server does.
                case AnimationHookType.Ethereal when !World.IsServer && hook is EtherealHook etherealHook:
                    SetEthereal(etherealHook.Ethereal != 0, false);
                    break;

                case AnimationHookType.NoDraw when !World.IsServer && hook is NoDrawHook noDrawHook:
                    SetNoDraw(noDrawHook.NoDraw != 0, false);
                    break;

                case AnimationHookType.Scale when !World.IsServer && hook is ScaleHook scaleHook:
                    SetScale(scaleHook.End, scaleHook.Time);
                    break;

                case AnimationHookType.SetOmega when !World.IsServer && hook is SetOmegaHook setOmegaHook:
                    SetOmega(setOmegaHook.Axis);
                    break;

                default:
                    World.AnimationHookSink?.Invoke(this, hook);
                    break;
            }
        }
    }
}
