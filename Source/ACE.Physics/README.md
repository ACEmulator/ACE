# ACE.Physics

The physics of Asheron's Call for a server and for a client: the landscape and its cells from the
dat files, collision and placement, movement, motion tables and animation. `Common` is for both
roles, `Client` holds a client's command interpreter. ACE.Server does not use it yet: it has its
own code in `ACE.Server/Physics`.

Keep this file current: a change to what it describes changes it in the same commit.

"Retail" is the retail client, decompiled in [acclient-AI-RE]. A retail function named below is in
the file linked after it, which is of the build of September 2013 (11.4186), the one with names.
The last client is 11.6096. [13-client-differences-2013-vs-2015.md] lists what it changed: a
client's world has its jump rules, and its other changes near physics were read in those notes
only. There is no retail server code. A server's world gives the results of `ACE.Server/Physics`
bit for bit, wherever the tests reach, so it has that code's rules for a server and its mistakes.
One difference shows: an object that the dat places indoors is in every room that it reaches into,
as in retail (`CEnvCell::init_static_objects`, [CEnvCell.c]). `ACE.Server/Physics` leaves about
one in a hundred out of a room, where nothing runs into it.

## Both Roles

- Reference `ACE.Physics.csproj` (net10.0). It brings in ACE.Common, ACE.DatLoader and ACE.Entity.
- Namespaces: `ACE.Physics.Common` and `ACE.Physics.Client`. Positions and frames are ACE.Entity's
  `WorldPosition` and `WorldFrame`.
- All state is in a `PhysicsWorld`. `PhysicsData` is the geometry of the dat files: it does not
  change, and worlds share it.

```csharp
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);     // the dat files' strings
DatManager.Initialize(datFolder, true);

var data = new PhysicsData(DatManager.PortalDat, DatManager.CellDat);
var world = new PhysicsWorld(data, role);            // PhysicsRole.Server or PhysicsRole.Client

world.CurrentTime = now;                             // the host's clock, in seconds

var landblock = world.GetLandblock(0xA9B4FFFF);      // loaded when it is asked for

// an object: its setup, its id, the host's object behind it, its motion table, its state
var obj = new PhysicsObj(world);

obj.MakeAnimObject(0x02000001, true);
obj.SetObjectId(objectId);
obj.SetWeenieObj(host);
obj.SetMotionTableId(0x09000001);
obj.State = PhysicsState.Gravity | PhysicsState.ReportCollisions | PhysicsState.EdgeSlide;

var point = new Vector3(60.0f, 108.0f, 0.0f);

point.Z = landblock.GetZ(point) + 0.05f;

var cellId = LandDefs.GetOutdoorCell(landblock.Id, point);

obj.Position.Cell = cellId;

if (!obj.EnterWorld(new WorldPosition(cellId, new WorldFrame(point, Quaternion.Identity))))
    obj.DestroyObject();                             // it found no place there
```

- `GetLandblock` loads a landblock with its buildings, the dat's objects and its scenery, and
  keeps it. A host that keeps the landblocks itself sets `LandblockSource`, makes them with
  `CreateLandblock` and calls `PostInit` once the source can find them. When it drops one it calls
  `Landblock.ReleaseShadowObjs` (`UnloadLandblock` does, for a landblock the world keeps) and
  names the neighbours of the ones around it again. Otherwise the landblock stays in memory, and
  the one that comes back adds its objects a second time.
- The host's object behind a physics object is a subclass of `WeenieObject`. The library asks it
  what the object is and calls it when something happens. An object without one, such as scenery,
  has `WeenieObject.None`.
- `PhysicsObj.MakeObject` makes an object of a setup or a model in one call. It answers null when
  the dat lacks the setup or the model of one of its parts.
- After `EnterWorld`, `Position` is where the object is and `CurCell` its cell.
- `MovementParameters` is a struct: `new MovementParameters()` has the defaults, `default` none.
- Locks: a cell's lists of objects, a world's tables of who sees whom, the loading of landblocks
  and cells. An object has none: the host keeps two threads from updating the same object, as
  ACE.Server's landblock groups do.
- Tests: `ACE.Server.Tests/Physics/Library`. Most need the dat files, in the folder that the
  environment variable `ACE_DAT_FILES` names: without it 173 of the project's 277 tests are
  skipped. Many compare a server's world with `ACE.Server/Physics` bit for bit, and go when that
  code goes.

### Differences From Retail

Deliberate:

- The longest step, `MaxQuantum`, is 0.1 s. Retail's is 0.2 s (`CPhysicsObj::update_object`,
  [CPhysicsObj.c]), with which a server's monsters spun and ran away (ACE #962).
- Nothing is drawn or heard, and there is no camera. Nothing sets `PerfectClip` or `IsViewer`,
  which retail sets for the camera's move alone (`SmartBox::update_viewer`, [SmartBox.c]). A host
  can make that move with the public calls of `Transition`, as `ViewerTests` does.
- The arithmetic is the C# port's, in floats. Retail turns a vector through a frame's matrix at
  53-bit precision (`Frame::cache`, [CFrame.c]) and counts an animation's frames in a double
  (`CSequence::update_internal`, [CSequence.c]). Kept: a server's results stay bit for bit, and
  retail's cannot be matched to the bit without a retail client to compare with.
- A transition of more than 1,000 steps is given up (`Transition.MaxSteps`, ACE #1356), so that no
  thread hangs in one. Retail has no limit (`CTransition::find_transitional_position`,
  [CTransition.c]). A step is the radius of the first sphere: 480 m for a human.
- An update that ends in no cell leaves the object where it was (ACE #2927). Retail takes it out
  of its cells and makes it inactive (`CPhysicsObj::SetPositionInternal`).
- An inelastic object that is stopped reports a collision with the environment, so that a
  server's spell projectile explodes (ACE #1028). Retail only zeroes the velocity
  (`CPhysicsObj::handle_all_collisions`).
- A cell is asked who may enter only when the move did not begin in it, and once in a move, or
  housing barriers bounce (ACE #2891). Retail asks at every step
  (`CObjCell::check_entry_restrictions`, [CObjCell.c]).
- The parts of an object without a collision tree are not moved with it (ACE #962), unless the
  world sets `UpdateAllParts`, as a client that draws does. A server does not pay for them.
- A placement that may slide and does not fit at once starts over only for an object without a
  target, or a spell projectile jumps above its target's head (ACE #2824). Retail has no such
  condition (`CTransition::validate_placement_transition`).
- A cell that is asked for is loaded: by a server's world itself, by a client's host if it chooses
  (`LandblockSource`). Retail never loads for a question: a cell outside its window is missing.
- A motion table's `re_modify` gives up a chain of modifiers past 32 levels. Retail's has no guard
  (`CMotionTable::re_modify`, [CMTable.c]) and runs out of stack on four motion tables of the
  dat: 0x090001A9, 0x090001FE, 0x0900020F and 0x09000230, with a turn and a sidestep or two turns.
- By default a move walks within 1 m of its end (ACE #873). Retail's default is 15 m
  (`MovementParameters::MovementParameters`, [CMovementManager.c]). It is read only for a move
  that names no threshold and may walk and run: a server's chess pieces. A client's moves take
  the threshold of their message. It becomes 15 when ACE.Server moves onto the library.

Not fixed yet: mistakes of the port, which `ACE.Server/Physics` has too. Each changes results, so
they stay until ACE.Server has moved onto the library. Retail's side is in the files named.

- The transition ([CTransition.c], [CSpherePath.c]):
  - `ValidateTransition` takes two frames for the same by their origins alone.
  - `CollisionInfo.Init` empties one list where `COLLISIONINFO::init` clears nine fields, and
    normals are stored at the length given, not as unit vectors.
  - `CheckWalkable` keeps the checked position where `RestoreCheckPos` reads it;
    `ValidateWalkable` answers "adjusted" every time; `TransitionalInsert` leaves "hit the back
    of a polygon" set; a turn on the spot sets the checked position before the rotation.
  - The placement search steps round its rings with pi; retail's constant is 3.1415999.
- Shapes ([CSphere.c], [CCylSphere.c], [CPolygon.c], [CBSPTree.c]):
  - `SlideSphere` answers OK for Collided when the two normals are opposite.
  - A polygon's `CheckWalkable` refuses one that faces away from "up", and stops at the first
    edge the centre lies outside of.
  - A tree: `PlacementInsert` keeps the hit polygon and the doubled radius between tries;
    `FindCollisions` checks the second sphere of a path-clipped object in the air;
    `StepSphereDown` does not mark the cells to be found again; `AdjustToPlacementPoly` turns
    the radius round once where retail does twice.
  - A cylinder: a step down onto it sets no contact cell, and the second sphere slides with the
    first one's offset.
  - `Plane.IntersectBox` adds its tolerance to the distance; `BBox.LocalToGlobal` can make a
    tilted box smaller; `CylinderDistance` of one cylinder above another answers the sideways
    overlap (retail: the gap in height; the direction is read from a lost comparison).
- Cells ([CObjCell.c], [CEnvCell.c], [CLandCell.c]):
  - The object loop of a cell skips the mover by id, not by object (`find_obj_collisions`).
    Scenery, the dat's objects and ACE's sight object all have id 0, so the sight check sees
    through scenery and the dat's objects. The child list compares ids likewise.
  - A search's set of cells is not emptied first (`find_cell_list`), so a transition's holds
    every cell along the path, and it is pruned as if "do not load cells" were set.
  - `CheckBuildingTransit` for parts adds the cell on the other side than retail's;
    `AddAllOutsideCells` measures from every part in turn; `EnvCell.PointInCell` asks the tree
    of a cell without portals, where retail answers "outside".
  - An entry taken off a cell's list leaves the order; retail moves the last one into the gap.
- Motions ([CMTable.c], [CMotionInterp.c], [CMoveToManager.c]):
  - An action by way of the style's default substate counts, for the way back, the animations
    of the way there: 1,318 of the dat's 11,708 such ways differ.
  - "Same direction" of two speeds takes zero for a sign of its own (`same_sign`: positive).
  - `EnterDefaultState` starts a new list of pending motions; `MotionsPending` answers from "is
    animating"; `GetCommand` picks run or walk by the distance, also with `CanCharge`.
- The object ([CPhysicsObj.c]):
  - An update that ends within 0.0002 of its start keeps the new origin, and `SetVelocity` takes
    any change: retail asks for more than the tolerance in both.
  - `MakePositionManager` wakes an object only when it makes the manager.
  - `TrackObjectCollision` reports every touch, retail the first. The profile is filled by the
    host of the object that is told, in retail by the other's. `ReportEnvironmentCollision`
    takes Missile off, retail AlignPath and PathClipped too. The end of a collision with an
    object that is gone is told to nobody. `CheckCollision` scales the stand-in sphere.
  - `SetPositionInternal` skips the collision check for storage and corpses, retail for hooks
    too. `SetPosition` does not read flag 0x200 and adjusts the caller's position. `UnsetParent`
    takes Hidden off, retail NoDraw. A part's model is the setup's, in retail the first of that
    model's degrade list.
- Frames, in ACE.Entity's `WorldFrame` ([CFrame.c]):
  - `GRotate` builds a turn by a vector from yaw, pitch and roll, in the object's space.
    `Frame::grotate` is one turn about the vector, in the space around. They agree about Z,
    which is every turn rate of the dat's motions.
  - `SetVectorHeading` swaps X and Y for a direction that is not level (read, not run);
    `SetHeading` adds M13; `InterpolateRotation` is linear, retail's spherical; `Subtract` turns
    the origin by the subtracted frame's rotation; `IsValid` allows 0.001 on the quaternion's
    length, retail on its square.

Retail's own quirks are kept: `MoveToPosition` measures the distance before it takes the new
parameters, `TurnToObject` puts the heading where it is overwritten, an update that turns
without moving counts as "not moved", and a placement that may not slide compares two
differences by their signs.

## For Servers

### How To Use

```csharp
sealed class Monster : WeenieObject
{
    public override bool IsCreature => true;
    public override bool IsMonster => true;

    public override void OnMoveComplete(WeenieError status)
    {
        // the move or turn has ended: attack, use the object, go on
    }

    public override void DoCollision(in ObjCollisionProfile profile, PhysicsObj target)
    {
        // the object has run into another
    }
}
```

```csharp
// when a landblock is loaded: its neighbours that are loaded
landblock.SetAdjacents(new[] { world.GetLandblock(0xA8B4FFFF), world.GetLandblock(0xA9B5FFFF) });

// a move to an object; MoveToPosition, TurnToObject and TurnToHeading are its siblings
var moveTo = new MovementParameters();

moveTo.DistanceToObject = 0.6f;

obj.MoveToObject(target, moveTo);

// each tick: the clock, then every object that moves or animates
world.CurrentTime = now;

if (obj.IsMovingOrAnimating)
    obj.UpdateObject();

// who the object sees
var visible = new List<PhysicsObj>();

obj.ObjMaint.GetVisibleObjectsValues(visible);

// when the host's object is gone
obj.DestroyObject();
```

- A world is a server's unless it is made with `PhysicsRole.Client`.
- The host steps each object (`UpdateObject`): the library has no loop for a server.
- Callbacks to override, by need:
  - what the object is: `IsCreature`, `IsMonster`, `IsCombatPet`, `IsStorage`, `IsCorpse`,
    `CreatureType`, `FoeType`, `Faction1Bits`, and `IsStale` for one that was freed;
  - a player: `IsPlayer`, `IsPK`, `IsPKLite`, `IsImpenetrable`, `PlayerKillerStatus`,
    `LastContact`, `InqRunRate`, `InqJumpVelocity`;
  - events: `OnMoveComplete`, `OnMotionDone`, the three `DoCollision` (an object, a missile's
    hit, the environment), `DoCollisionEnd`, `OnCellChanged`;
  - a player's newly visible objects: `OnObjectsVisible` and `OnObjectVisible`, which are
    today's `enqueue_objs` and `enqueue_obj`.
- A spell projectile's host answers `CollidesOnEntry` (yes, unless the server option
  `spell_projectile_ethereal` is on) and `SlidesOnEntry` (yes). Today's physics asks whether the
  world object is a `SpellProjectile`.
- A player whose client reports its place: `SetRequestPos`, then `UpdateObjectServerNew` for a
  player killer and `UpdateObjectServer` for the rest.
- `PhysicsObj.MoveToPosition` throws on an object without a movement manager. Its siblings make
  one.
- Names are today's in PascalCase (`update_object` is `UpdateObject`). Others: `get_minterp` is
  `GetMotionInterp`, `set_object_guid` is `SetObjectId`, `transition` is `FindTransition`,
  `LScape` and `ServerObjectManager` are the world (`GetLandblock`, `GetLandCell`, `GetObject`,
  `GetObjects` for a copy of them all),
  `PhysicsTimer.CurrentTime` is the world's, `Position.ObjCellID` is `WorldPosition.Cell`,
  `MovementParamFlags` is `ACE.Entity.Enum.MovementParams`, and `ObjectMaint`'s queries fill a
  list the caller gives.

### Differences From Retail

ACE's own rules for a server. A client's world has none of them:

- An object is stepped when its host asks. Retail's frame loop (`CPhysics::UseTime`,
  [CPhysics.c]) runs in a client's world.
- Who sees whom is kept in `ObjectMaint`, with ACE's targets and known players. Retail's client
  keeps the objects its server told it of (`CObjectMaint`, [CObjMaint.c]).
- The host is told when a move ends (`OnMoveComplete`): a monster's attack and a player's use of
  a far object wait for it. Retail's client tells nobody (`MoveToManager::CleanUpAndCallWeenie`,
  [CMoveToManager.c]).
- During a move a correcting turn ends with the heading snapped (ACE #1169), and a move ends "in
  range" (ACE #1559, for chess pieces). Both are for the low update rate of a server's
  monsters; `MoveToManager::HandleMoveToPosition` has neither.
- A creature goes by its interpreted motions. Retail asks whether the object is the client's own
  player (`CMotionInterp::apply_current_movement`, [CMotionInterp.c]).
- An object that is placed touching others reports those collisions when its host says so
  (`CollidesOnEntry`), so that a spell cast at point-blank range hits (ACE #2842).
- `EnterWorld` moves an object aside to find room only when it has no projectile target or its
  host asks (`SlidesOnEntry`): an arrow starts at its archer (ACE #2231). Retail always slides
  (`CPhysicsObj::enter_world`). And a place in another landblock than the one asked for is
  refused (ACE #3602): the host keeps its objects by landblock.
- A scattered spot stays in the landblock: outdoors on a slope that can be walked on, at the
  ground's height, indoors in a cell that holds it (ACE #1356). Retail moves x and y and keeps
  height and cell (`CPhysicsObj::SetScatterPositionInternal`).
- A player that moves does not pass through a missile aimed at it or at nothing (ACE #2822): the
  server finds a hit from both sides. In retail a mover passes through every missile
  (`OBJECTINFO::missile_ignore`, [CObjectInfo.c]).
- The box of an object with a collision tree enters the cells of its own landblock only (ACE
  #2547), so the part across a border may not block. Retail adds the cells of every landblock it
  holds (`CLandCell::add_cell_block`, [CLandCell.c]). Kept: a server's world loads a cell that
  is asked for, so one landblock would load the next.
- With no counterpart in retail: the sight object (`MakeObject` with `sightObj`, for the game
  code's line of sight), `Ballistics`, the touch test for hotspots (`IsTouching`, ACE #2364),
  and squared distances for a monster's aggro (`GetDistanceSqToObject`, ACE #2962).

Kept from today's ACE.Server: mistakes of the port that a client's world does not have. Not fixed
yet, for the same reason as above.

- `GetMotionInterp` tests the Static flag the wrong way round: it makes a Static object active
  and leaves a moving one alone (`CPhysicsObj::get_minterp`). The move and turn calls clear
  Active when they make the movement manager (`CPhysicsObj::MakeMovementManager` sets it).
- `MotionInterp` ([CMotionInterp.c]):
  - `SetHoldKey` handles "let go of run" and not "hold run";
  - `MotionAllowsJump` refuses a jump from Falling, where retail refuses Fallen, and has the
    purple power-ups three numbers low: the numbers of the 2013 client in the last client's enum;
  - `ReportExhaustion` applies the movement with "no jump" set;
  - `DoMotion` and `StopMotion` hand on some of the parameters, retail all.
- `MoveToManager` ([CMoveToManager.c]): `TurnToHeading` begins at the next update, retail in the
  call; `MoveToPosition` adds the final turn by the flag of the move before;
  `InitializeLocalVars` leaves the flags of a finished move.
- `Transition.EdgeSlide` slides before it puts the checked position back, which undoes the slide
  (`CTransition::edge_slide`). A human that runs at a precipice at 4 m a second, half of it
  along the edge, goes along at 0.67 m a second; retail's order gives 2.0.
- Animation: a setup's own animation is added at 0 frames a second and never plays, where
  retail has 30. Of a frame's hooks only "animation done" is carried out. A static object with
  an animation or a script of its own is never stepped (`CPhysicsObj::animate_static_object`),
  and no script is played.

### Places To Check In The World

For a person on a running server, as a second check beside the tests: each place is where a
change that ACE made to its physics shows. Do each on a server of master and on one that runs on
the library, and compare.

- None of this was done on a server. The places are from the world database (`/teleloc` lines
  are placed objects) and the dat files.
- `/teleloc` takes what `/loc` prints. `/god` helps where there are monsters or heat.
- Three need the host's part: 2 (`OnMoveComplete`), 4 (`CollidesOnEntry`), 5 (`SlidesOnEntry`).

1. **Monsters turn and chase** (`MaxQuantum`, the heading snap, aggro distance). `/telepoi
   Holtburg`, `/create drudgeskulker`. Circle it, run past it, stop behind it, keep changing
   direction. Look for one that spins, keeps turning, snaps round, runs off course or runs
   away, and for the distance at which it wakes.
2. **A move ends** (`OnMoveComplete`, the walk within 1 m). The same place. Let the monster
   reach you; use a door or an NPC from a distance. Look for anything that walks up and then
   does nothing, or drops to a walk well before it arrives.
3. **Chess pieces** (the "in range" rule). `/teleloc 0xA9B2002E 135.97 133.313 94.45`, a board
   south of Holtburg. Play some moves. Look for a piece that walks past its square, jitters or
   never ends its move.
4. **Spell projectiles** (`CollidesOnEntry`, the placement that starts over, the collision of a
   stopped object). `/telepoi Holtburg`, `/create drudgeskulker`. Cast bolts while touching
   it, from 1 to 2 m on flat ground and on a slope, at a closed door from both sides, at a
   wall, at the ground. Look for a spell that misses, passes through, appears above the
   target's head or hangs in the air.
5. **Arrows** (`SlidesOnEntry`, `MissileIgnore`). `/create tumerokscoutarcher`, an archer by its
   name. Stand touching it, in a doorway, behind a wall; run towards an arrow and across its
   path. Look for an arrow that starts beside the archer or beyond a wall, and a hit that does
   not land on a moving player.
6. **Scatter generators.** On a slope: `/teleloc 0xB6EE0004 9.423 83.401 176.305`, one of 21 in
   Aerlinthe's caldera. 1.1 m from a landblock's east edge:
   `/teleloc 0x700A003C 190.908 95.586 7.892`. Look for spawns in the air, under the ground or
   missing, and in the server's debug log for "resulted in ..., discarding" as often with both.
7. **Hellfires in volcano heat.** `/teleloc 0xB6EE000C 29.043 88.973 170.008`: three Hellfires
   are placed here, inside the Volcano Heat 50 m to the east, which reaches 134 m. Today's
   physics has an exception for an ethereal object in a placement, made for this spawn; the
   library has none, because nothing reaches it. Look for the Hellfires, there with both.
8. **Hotspots** (`IsTouching`). A bonfire: `/teleloc 0x0B70001D 87.176 108.126 90.005`. Stand in
   its middle and at its edge, then step out. Look for damage at each cycle inside and none
   outside. The heat of 7 does the same every 8 s.
9. **Housing barriers** (entry restrictions). A cottage:
   `/teleloc 0x3B9C000A 41.024 37.57 12.005`. A villa:
   `/teleloc 0x3EAC0035 150.147 119.421 18.005`. A mansion:
   `/teleloc 0x3ED0002C 121.029 76.917 38.005`. Each is the house's sign. Buy it, close it,
   and walk in as a stranger, a guest and the owner. Look for a stranger who gets in, an owner
   who bounces, and rubber-banding at the door.
10. **Doors** (parts without a collision tree are not moved). `/telepoi Holtburg`. Open and
    close the houses' doors and walk through. Look for a door that blocks when open or lets
    through when closed.
11. **Line of sight** (the sight object). `/telepoi Holtburg`, `/create mosswartshaman`, a
    caster by its name. Stand behind a wall, a house's corner and a tree. Look for a caster
    that fires through a wall, or does not fire with a clear line. Known, in both: it sees
    through scenery and the dat's objects.
12. **Under load, in the log.** The warning "avoided CurCell=null" as rarely as before, no null
    reference from the physics, and no world thread that hangs in a transition.
13. **A player's own motions**, with the server option `client_movement_formula` on. Run, jump
    and land with the run key held. Look for the player's place on the server and on other
    clients drifting apart.

No place is listed for an object whose box reaches across a landblock border: around six
landblocks none was found where the two rules differ for a human.

## For Clients

### How To Use

```csharp
sealed class Character : WeenieObject
{
    public override bool IsCreature => true;
    public override bool IsPlayer => true;

    // 0, the default, refuses every jump
    public override float JumpStaminaCost(float extent, int staminaCost) => staminaCost * extent;

    public override bool InqJumpVelocity(float extent, out float velocityZ)
    {
        velocityZ = 5.0f + 5.0f * extent;       // from the character's jump skill

        return true;
    }
}

sealed class Commands : CommandInterpreter
{
    public Commands(PhysicsWorld world) : base(world) { }

    // what the server is told
    protected override void SendMoveToState(RawMotionState rawState, in WorldPosition position,
        bool contact, bool standingLongJump, in MovementStamps stamps) { }

    protected override void SendAutonomousPosition(in WorldPosition position, bool contact,
        in MovementStamps stamps) { }

    protected override void SendJump(float extent, Vector3 velocity, in WorldPosition position,
        in MovementStamps stamps) { }
}
```

```csharp
// the player's own object, made as under Both Roles in a world of PhysicsRole.Client
world.PlayerObject = player;

var commands = new Commands(world);

commands.NewPlayer(player, true);

// a key is pressed, and let go
commands.HandleKeyboardCommand((uint)MotionCommand.WalkForward, true);
commands.HandleKeyboardCommand((uint)MotionCommand.WalkForward, false);

// each frame: the clock, then every object; they step when a thirtieth of a second has passed
world.CurrentTime = now;

if (world.UpdateObjects())
    commands.UseTime();

// the server says where another object is
other.MoveOrTeleport(position, teleportTimestamp, contact);

// the server says how an object moves: one of five Apply methods, by the kind of movement
if (other.AcceptMovement(movementTimestamp, serverControlTimestamp, autonomous))
{
    if (other == player)
        commands.LoseControlToServer();

    other.ApplyMoveToPosition(style, position, new MovementParameters(), runRate);
}
```

- `UpdateObjects` is the frame loop. Do not call `UpdateObject` for each frame: with steps half
  as long an object at the top of a jump stays there. `LastUpdate` is the time of the last step.
- Override `JumpStaminaCost`, and `InqRunRate` and `InqJumpVelocity` for the player.
- Set `LastMoveWasAutonomous` when an object is made from the server's description of it.
- A client that draws:
  - sets `AnimationHookSink` before it makes objects, and makes what it is told of: sounds,
    particles, lights, fades, a part's model replaced;
  - sets `UpdateAllParts`;
  - gives each object its script table and default script from the object's description
    (`SetScriptTableId`, `DefaultScript`, `DefaultScriptIntensity`) and calls `PlayScript` when
    the server sends an effect;
  - calls `Landblock.AnimateStaticObjects()` once a frame, after `UpdateObjects`, for each
    landblock it draws.
- A client that keeps the landblocks itself (`LandblockSource`) also sets `HeldLandblockSource`,
  which answers from its table and never loads. Without it an object's box keeps to its own
  landblock.

### Differences From Retail

Deliberate:

- Scripts are played only with `AnimationHookSink` set, so that a headless client spends nothing
  on them. Retail always plays them (`ScriptManager::UpdateScripts`, [CScriptManager.c]). A
  script can change an object's size: without the sink the object keeps the server's.
- A script's hooks are played in the file's order. Retail sorts them by time when it reads the
  script. All 4,248 scripts of the dat are in time order; whether retail's sort changes the
  order of hooks due at one time is not known.
- Effects are told to the host and not made. Carried out here: ethereal, no draw, the size and
  the turn rate.
- Static objects with an animation or a script of their own step when the host asks, a landblock
  at a time (`AnimateStaticObjects`). Retail steps one list for the world in
  `CPhysics::UseTime` ([CPhysics.c]).
- An object without a cell is not entered again when its cell arrives: a host that leaves
  landblocks out calls `ReenterVisibility` (retail: `CObjectMaint::InitObjCell`, [CObjMaint.c]).

Not fixed yet, or not compared:

- Indoors `GetAutonomyBlipDistance` gives 25 m to every player. Retail gives 25 m to the client's
  own player and 20 m to every other object.
- An object with a collision tree that came from the server and reached for a missing cell keeps
  it as missing: a mover's own set of cells is never emptied.
- Not compared with retail: `MoveOrTeleport`, `AcceptMovement` and the Apply methods against
  `CPhysicsObj::unpack_movement` ([CPhysicsObj.c]), and the last client beyond its jump rules.
- The client's code has no other implementation to be compared with: its tests show that it
  does what the decompiled client is read to do. This repository has no client that runs it.

### Places To Check In The World

For a person with a client that is built on the library, on a server where they may teleport.
None of this was done in a client: the places are from the library's tests and the dat files.

1. **The slide along a precipice.**
   `/teleloc 0xA21E002D 128.5 118.6 576.005 -0.258819 0 0 -0.965926`: a level floor 16 m above
   the land that ends to the south, and you look 30 degrees west of south. Run forward. Look
   for a slide west along the edge at half your running speed, without a stop and without
   going over.
2. **The slide along ground too steep to walk.**
   `/teleloc 0x09070032 150.36 47.5 69.65 -0.863 0 0 0.506`. Run forward. Look for a slide east
   along the edge at nearly your running speed: a retail client's character did that here.
3. **A landblock's edge.** `/teleloc 0xA9B40005 4 108 68 -0.707107 0 0 -0.707107`: you look
   west, 4 m from the edge. Run forward. Look for a run on into landblock 0xA8B4 without a
   stop or a jump back.
4. **The server's moves.** `/telepoi Holtburg`, `/create drudgeskulker`. Look for a monster
   that runs up, stops where it attacks and turns with you, without sliding or jumping.
5. **Jumps.** Anywhere. Charge a jump standing and running. Look for the height by the charge,
   and no jump while sitting, crouching or casting a spell.
6. **Doors.** `/telepoi Holtburg`. Open and close a door and walk through. Look for a door
   that swings, blocks when closed and lets through when open.
7. **Objects that move by themselves.** With an animation: scenery at
   `/teleloc 0xA8B40004 10.622 85.2 30.885`. With a script: an object at
   `/teleloc 0xC5A8000C 32.509 86.331 56.005`. Look for motion, or an effect, that goes on
   while you stand still.
8. **Footsteps.** Walk. Look for a sound at each step: three seconds of walking give ten.

[acclient-AI-RE]: https://github.com/Mag-nus/acclient-AI-RE
[13-client-differences-2013-vs-2015.md]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2015-10%2011.6096/docs/13-client-differences-2013-vs-2015.md
[CBSPTree.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cgeometry/CBSPTree.c
[CCylSphere.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cgeometry/CCylSphere.c
[CEnvCell.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/ccell/CEnvCell.c
[CFrame.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cgeometry/CFrame.c
[CLandCell.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/ccell/CLandCell.c
[CMTable.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/canim/CMTable.c
[CMotionInterp.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/canim/CMotionInterp.c
[CMoveToManager.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/canim/CMoveToManager.c
[CMovementManager.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/canim/CMovementManager.c
[CObjCell.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/ccell/CObjCell.c
[CObjMaint.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cobject/CObjMaint.c
[CObjectInfo.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cphysics/CObjectInfo.c
[CPhysics.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cphysics/CPhysics.c
[CPhysicsObj.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cphysobj/CPhysicsObj.c
[CPolygon.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cgeometry/CPolygon.c
[CScriptManager.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cphysobj/CScriptManager.c
[CSequence.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/canim/CSequence.c
[CSphere.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cgeometry/CSphere.c
[CSpherePath.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cphysics/CSpherePath.c
[CTransition.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/cphysics/CTransition.c
[SmartBox.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/smartbox/SmartBox.c
