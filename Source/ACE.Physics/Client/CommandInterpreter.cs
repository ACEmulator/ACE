using System;
using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

using Plane = System.Numerics.Plane;

namespace ACE.Physics.Client
{
    /// <summary>
    /// Turns what a player asks for (keys pressed and let go, the mouse, auto run, a jump) into the motions of the player's object, and
    /// says what the server is to be told about them. Written from the retail client's CommandInterpreter, and the jump from its combat
    /// system.<para />
    /// The host makes one for its world, gives it the player's object (<see cref="NewPlayer"/>), calls <see cref="UseTime"/> after each
    /// update of that object, and overrides the sends. When the server moves the player (a move to an object, a forced motion: a
    /// movement that <see cref="PhysicsObj.AcceptMovement"/> accepts for the player) the host calls <see cref="LoseControlToServer"/>:
    /// the next key takes control back.
    /// </summary>
    public abstract class CommandInterpreter
    {
        /// <summary>
        /// The longest the server goes without a position while the player moves, in seconds.
        /// </summary>
        public const double TimeBetweenPositionEvents = 1.0;

        private const float MinJumpExtent = 0.001f;
        private const uint NoCommand = 0x80000000;

        private const uint Ready = (uint)MotionCommand.Ready;
        private const uint WalkForward = (uint)MotionCommand.WalkForward;
        private const uint TurnRight = (uint)MotionCommand.TurnRight;
        private const uint TurnLeft = (uint)MotionCommand.TurnLeft;
        private const uint SideStepRight = (uint)MotionCommand.SideStepRight;
        private const uint SideStepLeft = (uint)MotionCommand.SideStepLeft;
        private const uint Jump = (uint)MotionCommand.Jump;

        protected readonly PhysicsWorld World;

        private readonly CommandList substateList = new CommandList();
        private readonly CommandList turnList = new CommandList();
        private readonly CommandList sidestepList = new CommandList();

        // a motion that is no key held, such as sitting down: it stays until another motion is asked for
        private bool transientState;

        private int actionStamp = 1;
        private double lastSentPositionTime;
        private WorldPosition lastSentPosition = new WorldPosition(0, WorldFrame.Identity);
        private Plane lastSentContactPlane;
        private double jumpChargeStart;

        protected CommandInterpreter(PhysicsWorld world)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));

            lastSentPositionTime = world.CurrentTime;
        }

        public PhysicsObj Player { get; private set; }

        /// <summary>
        /// How much of the player's movement the client decides: 0 nothing (it asks the server for every motion), 2 everything (it moves
        /// the player and tells the server where the player is). The game runs at 2.
        /// </summary>
        public uint AutonomyLevel { get; private set; } = 2;

        /// <summary>
        /// Whether the server moves the player at the moment. The keys held are kept, and take over again when the server is done.
        /// </summary>
        public bool ControlledByServer { get; private set; } = true;

        public bool IsEnabled { get; private set; } = true;

        public bool HoldRun { get; private set; }

        /// <summary>
        /// Whether the turn keys step sideways.
        /// </summary>
        public bool HoldSidestep { get; private set; }

        public bool AutoRun { get; private set; }

        public float AutoRunSpeed { get; private set; } = 1.0f;

        /// <summary>
        /// Whether a jump is being charged.
        /// </summary>
        public bool JumpPending { get; private set; }

        /// <summary>
        /// The player's option to turn with the mouse. Without it the three mouse members below do nothing.
        /// </summary>
        public bool UseMouseTurning { get; set; }

        public bool MouseLookActive { get; set; }

        public bool MouseLeftDown { get; set; }

        /// <summary>
        /// The object that the commands move from now on.
        /// </summary>
        /// <param name="autonomousMovement">Whether the player moves it. If not, the server has control at first.</param>
        public void NewPlayer(PhysicsObj player, bool autonomousMovement)
        {
            Player = player;

            if (autonomousMovement)
                ApplyCurrentMovement();
            else
                LoseControlToServer();
        }

        public bool IsActive()
        {
            return IsEnabled && Player != null;
        }

        /// <summary>
        /// Whether the client takes the player's position from the server.
        /// </summary>
        public bool UsePositionFromServer()
        {
            return AutonomyLevel != 2;
        }

        public bool SetAutonomyLevel(uint level)
        {
            if (level > 2)
                return false;

            AutonomyLevel = level;

            SendAutonomyLevel(level);

            return true;
        }

        public void Enable()
        {
            IsEnabled = true;

            SetHoldRun(HoldRun);
        }

        /// <summary>
        /// Lets go of every key and takes no more commands.
        /// </summary>
        public void Disable()
        {
            ClearAllCommands();
            SetHoldRun(false);

            HoldSidestep = false;

            if (AutonomyLevel != 0 && Player != null && !ControlledByServer)
            {
                ApplyCurrentMovement();
                SendMovementEvent();
            }

            IsEnabled = false;
        }

        public void HandleLogOff()
        {
            Disable();
        }

        /// <summary>
        /// The server moves the player from now on.
        /// </summary>
        public void LoseControlToServer()
        {
            if (AutonomyLevel == 0)
                return;

            ControlledByServer = true;

            SetAutoRun(false, false);
            FinishJump();
        }

        /// <summary>
        /// The player moves the object again: what the server had it do is stopped, and the keys held apply.
        /// </summary>
        public virtual void TakeControlFromServer()
        {
            if (!ControlledByServer || AutonomyLevel == 0 || PlayerIsDead())
                return;

            ControlledByServer = false;

            if (Player != null)
            {
                Player.LastMoveWasAutonomous = true;
                Player.StopCompletely(true);
                Player.StopInterpolating();
            }

            SetHoldRun(HoldRun);
            ApplyCurrentMovement();
        }

        /// <summary>
        /// The window has lost the keyboard: every key is let go.
        /// </summary>
        public void LoseKeyboardFocus()
        {
            substateList.ClearKeyboardCommands();
            turnList.ClearKeyboardCommands();
            sidestepList.ClearKeyboardCommands();

            SetHoldRun(false);

            HoldSidestep = false;

            FinishJump();

            if (AutonomyLevel != 0 && !ControlledByServer)
            {
                ApplyCurrentMovement();
                SendMovementEvent();
            }
        }

        public void PlayerTeleported()
        {
            SetAutoRun(false, true);
            SendMovementEvent();
        }

        public bool PlayerIsDead()
        {
            if (Player == null)
                return false;

            var state = Player.InqInterpretedMotionState();

            return state != null && state.ForwardCommand == (uint)MotionCommand.Dead;
        }

        public bool IsStandingStill()
        {
            return Player == null || Player.GetMotionInterp().IsStandingStill();
        }

        public void HandleExhaustion()
        {
            if (Player != null)
                Player.ReportExhaustion();
        }

        /// <summary>
        /// A key was pressed or let go.
        /// </summary>
        /// <param name="command">The motion of the key, <see cref="MotionCommand.HoldRun"/>, <see cref="MotionCommand.HoldSidestep"/> or
        /// <see cref="MotionCommand.AutoRun"/>.</param>
        public void HandleKeyboardCommand(uint command, bool start, float speed = 1.0f)
        {
            if (!IsActive())
                return;

            if (command == (uint)MotionCommand.AutoRun)
            {
                AutoRunSpeed = speed;

                ToggleAutoRun();
                SendMovementEvent();

                return;
            }

            if ((command & (uint)CommandMask.UI) != 0)
                return;

            var mouse = false;
            var newHoldRun = false;

            // the server has the player: the key let go is forgotten, and that is all
            if (ControlledByServer && !start)
            {
                NukeCommand(ref command, ref start, ref speed, ref mouse, ref newHoldRun);
                return;
            }

            TakeControlFromServer();

            if (command == (uint)MotionCommand.HoldRun || command == (uint)MotionCommand.HoldSidestep)
            {
                if (command == (uint)MotionCommand.HoldRun)
                    SetHoldRun(start);
                else
                    SetHoldSidestep(start);

                if (!Player.GetMotionInterp().IsStandingStill())
                    SendMovementEvent();

                return;
            }

            if (!BookkeepCommandAndModifyIfNecessary(ref command, ref start, ref speed, ref mouse, ref newHoldRun))
            {
                SendMovementEvent();
                return;
            }

            ApplyHoldKeysToCommand(ref command);
            MovePlayer(command, start, speed, mouse, newHoldRun);

            if (command != Jump)
                SendMovementEvent();
        }

        /// <summary>
        /// The mouse asks for a motion, or stops asking.
        /// </summary>
        public void HandleMouseMovementCommand(uint command, bool start, float speed, bool holdRun)
        {
            if (!IsActive())
                return;

            if (!start)
                speed = 1.0f;

            TakeControlFromServer();

            var mouse = true;

            if (BookkeepCommandAndModifyIfNecessary(ref command, ref start, ref speed, ref mouse, ref holdRun))
            {
                MovePlayer(command, start, speed, mouse, holdRun);
                SendMovementEvent();
            }
        }

        /// <summary>
        /// The left mouse button, which walks while the mouse looks around.
        /// </summary>
        /// <returns>Whether the button was used.</returns>
        public bool HandleSelectLeft(bool start)
        {
            MouseLeftDown = start;

            if (!UseMouseTurning || !MouseLookActive)
                return false;

            MovePlayer(WalkForward, start, 1.0f, true, true);
            SendMovementEvent();

            return true;
        }

        public void SetHoldRun(bool value)
        {
            if (Player == null)
                return;

            HoldRun = value;

            // with the option that the player runs by itself, the key walks
            var run = HoldRun != UITogglesRun();

            if (AutonomyLevel != 0)
                Player.GetMotionInterp().SetHoldRun(run, true);
            else if (run)
                SendDoMovement((uint)MotionCommand.HoldRun, 1.0f, HoldKey.Invalid);
            else
                SendStopMovement((uint)MotionCommand.HoldRun, HoldKey.Invalid);
        }

        /// <summary>
        /// The option that the player runs by itself has changed.
        /// </summary>
        public void UpdateToggleRun()
        {
            SetHoldRun(HoldRun);
            SendMovementEvent();
        }

        public void SetHoldSidestep(bool value)
        {
            MoveListHead(turnList, false);

            HoldSidestep = value;

            ApplyCurrentMovement();
        }

        public void ToggleAutoRun()
        {
            SetAutoRun(!AutoRun, true);
        }

        public void SetAutoRun(bool value, bool applyMovement)
        {
            if (value == AutoRun)
                return;

            AutoRun = value;
            transientState = false;

            if (value)
                TakeControlFromServer();

            OnAutoRunChanged(value);

            if (applyMovement)
                ApplyCurrentMovement();
        }

        public void ClearAllCommands()
        {
            substateList.ClearAllCommands();
            turnList.ClearAllCommands();
            sidestepList.ClearAllCommands();
        }

        /// <summary>
        /// Lets go of everything and stops the player.
        /// </summary>
        public bool StopCompletely()
        {
            if (Player == null)
                return false;

            ClearAllCommands();
            SetAutoRun(false, false);

            Player.StopCompletely(true);

            SendMovementEvent();

            return true;
        }

        /// <summary>
        /// Stops the player unless the server moves it.
        /// </summary>
        public bool MaybeStopCompletely()
        {
            return ControlledByServer || StopCompletely();
        }

        /// <summary>
        /// Stops a turn that the mouse began.
        /// </summary>
        public void StopDrift()
        {
            if (Player == null)
                return;

            var movementParams = new MovementParameters { SetHoldKey = false, HoldKeyToApply = HoldKey.None };

            Player.StopMotion(TurnRight, movementParams, true);
            Player.StopMotion(TurnLeft, movementParams, true);
        }

        public bool TurnToHeading(float heading, bool run)
        {
            if (!IsActive())
                return false;

            var movementParams = new MovementParameters { DesiredHeading = heading, Speed = 1.0f, StopCompletely = false };

            if (run)
                movementParams.HoldKeyToApply = HoldKey.Run;

            Player.TurnToHeading(movementParams);

            return true;
        }

        /// <summary>
        /// Has the player do what the keys held, the mouse and auto run ask for.
        /// </summary>
        public void ApplyCurrentMovement()
        {
            if (Player == null)
                return;

            if (AutoRun)
                MovePlayer(WalkForward, true, AutoRunSpeed, true, true);
            else if (!substateList.IsEmpty)
                MoveListHead(substateList, true);
            else if (!transientState)
                MovePlayer(Ready, true, 1.0f, false, false);

            if (!turnList.IsEmpty)
                MoveListHead(turnList, true);
            else
            {
                MovePlayer(SideStepRight, false, 1.0f, false, false);
                MovePlayer(TurnRight, false, 1.0f, false, false);
            }

            if (!sidestepList.IsEmpty)
                MoveListHead(sidestepList, true);
            else
                MovePlayer(SideStepRight, false, 1.0f, false, false);
        }

        /// <summary>
        /// Starts or stops a motion of the player.
        /// </summary>
        /// <param name="mouse">Whether the mouse asks, which says by itself whether to run (<paramref name="newHoldRun"/>).</param>
        public void MovePlayer(uint command, bool start, float speed, bool mouse, bool newHoldRun)
        {
            if (Player == null || Player.InqInterpretedMotionState() == null)
                return;

            if (PlayerIsDead())
            {
                LoseKeyboardFocus();
                SetAutoRun(false, false);

                return;
            }

            if (UseMouseTurning && (mouse || MouseLookActive))
                TurnWithTheMouse(ref command, ref start, ref speed, mouse, newHoldRun);

            var holdKey = HoldKey.Invalid;

            if (mouse)
                holdKey = newHoldRun ? HoldKey.Run : HoldKey.None;

            if (AutonomyLevel == 0)
            {
                MovePlayerNonAutonomous(command, start, speed, holdKey);
                return;
            }

            // a jump has its own way: CommenceJump and DoJump
            if (command == Jump)
                return;

            var movementParams = new MovementParameters { HoldKeyToApply = holdKey };

            if (mouse)
                movementParams.SetHoldKey = false;

            if (!start)
            {
                Player.StopMotion(command, movementParams, true);
                return;
            }

            var isAction = (command & (uint)CommandMask.Action) != 0;

            movementParams.ActionStamp = actionStamp;
            movementParams.Autonomous = true;
            movementParams.Speed = speed;

            if (isAction)
                StopCompletely();

            var error = Player.DoMotion(command, movementParams);

            if (error != WeenieError.None)
                OnMovementRefused(error);
            else if (isAction)
                actionStamp++;
        }

        /// <summary>
        /// Called after each update of the player's object: tells the server where the player is when it is time to, and takes control
        /// back from the server when it is done and a key is held.
        /// </summary>
        public void UseTime()
        {
            if (ShouldSendPositionEvent())
                SendPositionEvent();

            if (Player != null && IsEnabled && ControlledByServer && !Player.MotionsPending() && !Player.IsMovingTo() &&
                (!substateList.IsEmpty || !turnList.IsEmpty || !sidestepList.IsEmpty || AutoRun))
            {
                TakeControlFromServer();
            }
        }

        /// <summary>
        /// Whether the server is to be told where the player is: the player has moved and the last time is long enough ago, or it has
        /// changed cell or the ground under it.
        /// </summary>
        public bool ShouldSendPositionEvent()
        {
            if (!IsActive() || AutonomyLevel != 2)
                return false;

            if (lastSentPosition.Cell != Player.Position.Cell)
                return true;

            if (lastSentPositionTime + TimeBetweenPositionEvents < World.CurrentTime)
                return !IsEqual(lastSentPosition.Frame, Player.Position.Frame);

            return !IsEqual(lastSentContactPlane, Player.ContactPlane);
        }

        /// <summary>
        /// Tells the server what the player does.
        /// </summary>
        public void SendMovementEvent()
        {
            if (Player == null || AutonomyLevel == 0)
                return;

            var rawState = Player.InqRawMotionState();

            if (rawState == null)
                return;

            var standingLongJump = Player.GetMotionInterp().StandingLongJump;

            SendMoveToState(rawState, Player.Position, IsOnTheGround(), standingLongJump, new MovementStamps(Player));

            lastSentPositionTime = World.CurrentTime;
        }

        /// <summary>
        /// Tells the server where the player is. A player in the air tells nothing.
        /// </summary>
        public void SendPositionEvent()
        {
            if (Player == null || !IsOnTheGround())
                return;

            if (!LandDefs.InboundValidCellId(Player.Position.Cell) || !Player.Position.Frame.IsValid())
                return;

            SendAutonomousPosition(Player.Position, true, new MovementStamps(Player));

            lastSentPositionTime = World.CurrentTime;
            lastSentPosition = Player.Position;
            lastSentContactPlane = Player.ContactPlane;
        }

        /// <summary>
        /// The jump key goes down: the jump gathers power until <see cref="DoJump"/>.
        /// </summary>
        public virtual void CommenceJump()
        {
            if (JumpPending || Player == null)
                return;

            var error = Player.GetMotionInterp().ChargeJump();

            if (error != WeenieError.None)
            {
                OnMovementRefused(error);
                return;
            }

            JumpPending = true;
            jumpChargeStart = World.CurrentTime;

            SendMovementEvent();
        }

        /// <summary>
        /// The jump key comes up: the player jumps with the power gathered.
        /// </summary>
        public virtual void DoJump(bool autonomous = true)
        {
            if (!autonomous)
            {
                // the retail client asks for the power after it has dropped the jump: it sends none
                FinishJump();
                SendJumpNonAutonomous(0.0f);

                return;
            }

            if (!JumpPending)
                return;

            var extent = GetJumpExtent();

            if (extent < MinJumpExtent)
                extent = MinJumpExtent;

            FinishJump();

            var error = Player.GetMotionInterp().Jump(extent, 0);
            var velocity = Player.GetLocalPhysicsVelocity();

            if (error == WeenieError.None)
                SendJump(extent, velocity, Player.Position, new MovementStamps(Player));
            else
                OnMovementRefused(error);
        }

        /// <summary>
        /// Drops a jump that is being charged.
        /// </summary>
        public virtual void FinishJump()
        {
            if (Player != null)
                Player.GetMotionInterp().StandingLongJump = false;

            JumpPending = false;
        }

        /// <summary>
        /// The power of the jump being charged, from 0 to 1: the retail client's power bar, which is full after a second (after 0.8 s with
        /// a weapon in each hand).
        /// </summary>
        protected virtual float GetJumpExtent()
        {
            var state = Player.InqInterpretedMotionState();
            var full = state != null && state.CurrentStyle == (uint)MotionCommand.DualWieldCombat ? 0.8 : 1.0;

            return (float)Math.Clamp((World.CurrentTime - jumpChargeStart) / full, 0.0, 1.0);
        }

        /// <summary>
        /// The player's option to run without the run key held. The key then walks.
        /// </summary>
        protected virtual bool UITogglesRun()
        {
            return false;
        }

        /// <summary>
        /// The player asks to go somewhere by itself: auto run ends. The retail client also ends an attack that repeats.
        /// </summary>
        protected virtual void HandleNewForwardMovement()
        {
            SetAutoRun(false, true);
        }

        /// <summary>
        /// Auto run was switched on or off. The retail client says so in the chat window.
        /// </summary>
        protected virtual void OnAutoRunChanged(bool on)
        {
        }

        /// <summary>
        /// The player's object refused a motion or a jump. The retail client says why in the chat window for some of the reasons:
        /// too tired, not in combat, not in this position, not in the air, too loaded.
        /// </summary>
        protected virtual void OnMovementRefused(WeenieError error)
        {
        }

        /// <summary>
        /// The player's motions have changed (the game's MoveToState). The state is the player's own: read it during the call.
        /// </summary>
        /// <param name="contact">Whether the player stands on the ground.</param>
        protected abstract void SendMoveToState(RawMotionState rawState, in WorldPosition position, bool contact, bool standingLongJump, in MovementStamps stamps);

        /// <summary>
        /// Where the player is (the game's AutonomousPosition).
        /// </summary>
        protected abstract void SendAutonomousPosition(in WorldPosition position, bool contact, in MovementStamps stamps);

        /// <summary>
        /// The player has jumped.
        /// </summary>
        /// <param name="velocity">The player's velocity as the player faces.</param>
        protected abstract void SendJump(float extent, Vector3 velocity, in WorldPosition position, in MovementStamps stamps);

        /// <summary>
        /// The autonomy level was set.
        /// </summary>
        protected virtual void SendAutonomyLevel(uint level)
        {
        }

        /// <summary>
        /// At autonomy level 0: the player asks the server to start a motion.
        /// </summary>
        protected virtual void SendDoMovement(uint motion, float speed, HoldKey holdKey)
        {
        }

        /// <summary>
        /// At autonomy level 0: the player asks the server to stop a motion.
        /// </summary>
        protected virtual void SendStopMovement(uint motion, HoldKey holdKey)
        {
        }

        /// <summary>
        /// At autonomy level 0: the player asks the server for a jump.
        /// </summary>
        protected virtual void SendJumpNonAutonomous(float extent)
        {
        }

        private CommandList WhichList(uint command)
        {
            switch (command)
            {
                case TurnRight:
                case TurnLeft:
                    return turnList;

                case SideStepRight:
                case SideStepLeft:
                    return sidestepList;
            }

            // the motions that last as long as their key is held
            const uint held = (uint)(CommandMask.SubState | CommandMask.Toggle);

            return (command & held) == held ? substateList : null;
        }

        private void AddCommand(uint command, float speed, bool mouse, bool newHoldRun)
        {
            var isSubState = (command & (uint)CommandMask.SubState) != 0;
            var list = WhichList(command);

            if (list != null)
            {
                list.AddCommand(command, speed, mouse, newHoldRun);

                if (isSubState)
                {
                    if (list == substateList)
                        HandleNewForwardMovement();

                    transientState = false;
                }
            }
            else if (isSubState && (command & (uint)CommandMask.Toggle) == 0)
            {
                HandleNewForwardMovement();

                if (command != Ready)
                    transientState = true;
            }
        }

        /// <summary>
        /// Forgets a command that is no longer asked for.
        /// </summary>
        /// <returns>Whether the player's motion changes: either the command stops, or the one that was held before it starts again, and
        /// the arguments then say which.</returns>
        private bool NukeCommand(ref uint command, ref bool start, ref float speed, ref bool mouse, ref bool newHoldRun)
        {
            var list = WhichList(command);

            if (list == null)
                return false;

            if (!list.RemoveCommand(command, mouse) || transientState || AutoRun && list == substateList)
                return false;

            if (!list.IsEmpty)
            {
                var head = list.Head;

                command = head.Command;
                speed = head.Speed;
                start = true;
                mouse = head.Mouse;
                newHoldRun = head.HoldRun;
            }

            return true;
        }

        private bool BookkeepCommandAndModifyIfNecessary(ref uint command, ref bool start, ref float speed, ref bool mouse, ref bool newHoldRun)
        {
            if (command == Jump)
                return true;

            if (start)
            {
                AddCommand(command, speed, mouse, newHoldRun);
                return true;
            }

            return NukeCommand(ref command, ref start, ref speed, ref mouse, ref newHoldRun);
        }

        private void ApplyHoldKeysToCommand(ref uint command)
        {
            if (!HoldSidestep)
                return;

            if (command == TurnRight)
                command = SideStepRight;
            else if (command == TurnLeft)
                command = SideStepLeft;
        }

        // starts or stops the command of a list that counts
        private void MoveListHead(CommandList list, bool start)
        {
            if (list.IsEmpty)
                return;

            var head = list.Head;

            if (head.Mouse)
            {
                MovePlayer(head.Command, start, head.Speed, true, head.HoldRun);
                return;
            }

            var command = head.Command;

            ApplyHoldKeysToCommand(ref command);
            MovePlayer(command, start, head.Speed, false, false);
        }

        // While the mouse looks around, the turn keys step sideways. When it lets go, a turn key still held turns again.
        private void TurnWithTheMouse(ref uint command, ref bool start, ref float speed, bool mouse, bool newHoldRun)
        {
            var turnHead = turnList.IsEmpty ? NoCommand : turnList.Head.Command;
            var sidestepHead = sidestepList.IsEmpty ? NoCommand : sidestepList.Head.Command;

            var cancelSidestepRight = false;
            var cancelSidestepLeft = false;
            var cancelTurnRight = false;
            var cancelTurnLeft = false;
            var startSidestepRight = false;
            var startSidestepLeft = false;
            var startTurnRight = false;
            var startTurnLeft = false;

            if (!mouse)
            {
                if (command == TurnRight)
                {
                    if (start)
                    {
                        cancelTurnRight = true;
                        startSidestepRight = true;
                    }
                    else
                        cancelSidestepRight = true;
                }
                else if (command == TurnLeft)
                {
                    if (start)
                    {
                        cancelTurnLeft = true;
                        startSidestepLeft = true;
                    }
                    else
                        cancelSidestepLeft = true;
                }
                else
                {
                    cancelTurnRight = true;
                    cancelTurnLeft = true;
                }
            }
            else if (!MouseLookActive)
            {
                if (turnHead == TurnRight)
                {
                    cancelSidestepRight = true;
                    startTurnRight = true;
                }
                else if (turnHead == TurnLeft)
                {
                    cancelSidestepLeft = true;
                    startTurnLeft = true;
                }
            }
            else if (command == (uint)MotionCommand.MouseLook)
            {
                if (turnHead == TurnRight)
                {
                    cancelTurnRight = true;

                    if (sidestepHead == SideStepLeft)
                        startSidestepLeft = true;
                    else
                        startSidestepRight = true;
                }
                else if (turnHead == TurnLeft)
                {
                    if (sidestepHead != SideStepRight)
                    {
                        cancelTurnLeft = true;
                        startSidestepLeft = true;
                    }
                    else
                    {
                        cancelTurnRight = true;
                        startSidestepRight = true;
                    }
                }
                else if (MouseLeftDown)
                {
                    start = true;
                    command = WalkForward;
                }
            }

            var movementParams = new MovementParameters { HoldKeyToApply = HoldKey.Invalid };

            if (mouse)
            {
                movementParams.SetHoldKey = false;
                movementParams.HoldKeyToApply = newHoldRun ? HoldKey.Run : HoldKey.None;
            }

            TakeControlFromServer();

            if (cancelSidestepRight)
                Player.StopMotion(SideStepRight, movementParams, true);

            if (cancelSidestepLeft)
                Player.StopMotion(SideStepLeft, movementParams, true);

            if (cancelTurnRight)
                Player.StopMotion(TurnRight, movementParams, true);

            if (cancelTurnLeft)
                Player.StopMotion(TurnLeft, movementParams, true);

            if (startTurnRight)
            {
                start = true;
                command = TurnRight;
            }

            if (startTurnLeft)
            {
                start = true;
                command = TurnLeft;
            }

            if (startSidestepRight)
            {
                start = true;
                command = SideStepRight;
                speed = 1.0f;
            }

            if (startSidestepLeft)
            {
                start = true;
                command = SideStepLeft;
                speed = 1.0f;
            }
        }

        private void MovePlayerNonAutonomous(uint command, bool start, float speed, HoldKey holdKey)
        {
            if (command == Jump)
            {
                if (start)
                    CommenceJump();
                else
                    DoJump(false);
            }
            else if (start)
                SendDoMovement(command, speed, holdKey);
            else
                SendStopMovement(command, holdKey);
        }

        private bool IsOnTheGround()
        {
            const TransientStateFlags onGround = TransientStateFlags.Contact | TransientStateFlags.OnWalkable;

            return (Player.TransientState & onGround) == onGround;
        }

        // retail: Frame::is_equal
        private static bool IsEqual(in WorldFrame a, in WorldFrame b)
        {
            return MathF.Abs(a.Origin.X - b.Origin.X) <= PhysicsGlobals.Epsilon &&
                MathF.Abs(a.Origin.Y - b.Origin.Y) <= PhysicsGlobals.Epsilon &&
                MathF.Abs(a.Origin.Z - b.Origin.Z) <= PhysicsGlobals.Epsilon &&
                MathF.Abs(a.Orientation.W - b.Orientation.W) < PhysicsGlobals.Epsilon &&
                MathF.Abs(a.Orientation.X - b.Orientation.X) < PhysicsGlobals.Epsilon &&
                MathF.Abs(a.Orientation.Y - b.Orientation.Y) < PhysicsGlobals.Epsilon &&
                MathF.Abs(a.Orientation.Z - b.Orientation.Z) < PhysicsGlobals.Epsilon;
        }

        // retail: Plane::operator==
        private static bool IsEqual(Plane a, Plane b)
        {
            return MathF.Abs(a.Normal.X - b.Normal.X) <= PhysicsGlobals.Epsilon &&
                MathF.Abs(a.Normal.Y - b.Normal.Y) <= PhysicsGlobals.Epsilon &&
                MathF.Abs(a.Normal.Z - b.Normal.Z) <= PhysicsGlobals.Epsilon &&
                MathF.Abs(a.D - b.D) < PhysicsGlobals.Epsilon;
        }
    }
}
