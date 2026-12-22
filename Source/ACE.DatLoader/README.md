# ACE.DatLoader

Reads and writes the dat files of the Asheron's Call client. Every file type is a class with public
get/set properties, an `Unpack` and a `Pack`. ACE.Server reads with it. Clients, tools and editors
can read and write with it.

Keep this file current: a change to what it describes changes it in the same commit.

## How To Use

### Set up

- Reference `ACE.DatLoader.csproj` (net10.0). It brings in ACE.Entity and ACE.Common.
- Call `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` once, before a dat is opened.
  The strings are in code page 1252. Without the provider, opening the portal dat throws
  `NotSupportedException`.
- Log messages go to `ACE.Common.Logging.LogManager.Factory`. Add a provider to see them.

### Open the dat files

```csharp
DatManager.Initialize(folder, keepOpen: true);

DatManager.CellDat      // client_cell_1.dat (loadCell: false leaves it out)
DatManager.PortalDat    // client_portal.dat
DatManager.LanguageDat  // client_local_English.dat
DatManager.HighResDat   // client_highres.dat, null when the file is not there
```

- A file that is not there is logged, not thrown. Its property stays null.
- `keepOpen: true` holds one handle for each dat. Any number of threads read from it at a time, and
  nothing closes it. With `false`, every read opens the file.
- One dat without `DatManager`: `new DatDatabase(path, keepOpen)`, or `PortalDatDatabase`,
  `CellDatDatabase`, `LanguageDatDatabase`. These read through `DatManager.PortalDat` and so need
  `Initialize`: `BaseProperty.Unpack` (in `DbProperty`, and in `LayoutDesc` through `StateDesc`),
  `MotionTable`'s `GetAnimationLength`, `GetAttackFrames` and the like, and the bitmap of an indexed
  `Texture`.

### Read a file

```csharp
var gfxObj = DatManager.PortalDat.ReadFromDat<GfxObj>(0x01000001);
var landblock = DatManager.CellDat.ReadFromDat<CellLandblock>(0xA9B4FFFF);

// the file as it is stored
byte[] bytes = DatManager.PortalDat.GetReaderForFile(0x01000001).Buffer;

// an object of your own, to change
var mine = new GfxObj();
using (var reader = new BinaryReader(new MemoryStream(bytes)))
    mine.Unpack(reader);
```

- `ReadFromDat` is thread safe. It unpacks a file once and keeps the object in `FileCache` for good.
  Every caller gets that one object, so a change to it is a change for all of them. `FileCache` is
  public: take entries out of it to free memory.
- An id that the dat does not have: `ReadFromDat` logs it and returns an empty object, which it
  keeps. `GetReaderForFile` returns null. Ask `AllFiles.ContainsKey(id)` first.
- Nothing checks the class against the id. The wrong class throws (`InvalidCastException` for an id
  that is in the cache) or reads nonsense.
- `AllFiles` is the dat's directory, id to `DatFile`: size, offset, iteration, and
  `GetFileType(DatDatabaseType)`. `GetFileType` writes a line to the console for an id it does not
  know.
- Read when the dat is opened: on `PortalDat`, `BadData`, `ChatPoseTable`, `CharGen`,
  `ContractTable`, `GeneratorTable`, `MasterProperty`, `NameFilterTable`, `RegionDesc`,
  `SecondaryAttributeTable`, `SkillTable`, `SpellComponentsTable`, `SpellTable`, `TabooTable` and
  `XpTable`; on `LanguageDat`, `CharacterTitles`.
- `DatManager.Initialize` adds the ten retired weapon skills to `SkillTable` where the dat does not
  have them. A `PortalDatDatabase` that is opened by hand does not get them.
- `Texture.GetBitmap`, and `ExportTexture` for all but JPEG, need System.Drawing: Windows only.
  `SourceData`, `Width`, `Height`, `Format` and `DxtUtil` work everywhere.

### Which class reads which id

Portal dat, by the id's first byte:

```
0x01 GfxObj            0x10 ClothingTable       0x26 ActionMap
0x02 SetupModel        0x11 GfxObjDegradeInfo   0x27 DualDidMapper
0x03 Animation         0x12 Scene               0x30 CombatManeuverTable
0x04 Palette           0x13 RegionDesc          0x31 LanguageString
0x05 SurfaceTexture    0x14 KeyMap              0x32 ParticleEmitterInfo
0x06 Texture           0x15 RenderTexture       0x33 PhysicsScript
0x08 Surface           0x16 RenderMaterial      0x34 PhysicsScriptTable
0x09 MotionTable       0x17 MaterialModifier    0x39 MasterProperty
0x0A Wave              0x18 MaterialInstance    0x40 Font
0x0D Environment       0x20 SoundTable          0x78 DbProperty
0x0F PaletteSet        0x22 EnumMapper
                       0x25 DidMapper
```

Portal dat, single files (most of the classes have a `FILE_ID`):

```
0x0E000002 CharGen                   0x0E00000F SpellComponentsTable
0x0E000003 SecondaryAttributeTable   0x0E000018 XpTable
0x0E000004 SkillTable                0x0E00001A BadData
0x0E000007 ChatPoseTable             0x0E00001D ContractTable
0x0E00000D GeneratorTable            0x0E00001E TabooTable
0x0E00000E SpellTable                0x0E000020 NameFilterTable
0x0E01nnnn QualityFilter
```

Other dats:

```
cell      xxyyFFFF CellLandblock   xxyyFFFE LandblockInfo   xxyynnnn EnvCell (nnnn from 0x0100)
language  0x21 LayoutDesc          0x23 StringTable         0x41 LanguageInfo
highres   0x06 Texture
every dat 0xFFFF0001 Iteration
```

`DatFile.GetFileType` holds the same table. In the cell dat it calls `0xFFFF0001` an `EnvCell`.

### Write

```csharp
// the bytes that Unpack reads
using (var stream = new MemoryStream())
using (var writer = new BinaryWriter(stream))
{
    gfxObj.Pack(writer);
    writer.Flush();
    byte[] packed = stream.ToArray();
}

// a new dat file
var source = DatManager.PortalDat;

using (var writer = new DatDatabaseWriter(path, source.Header))
{
    // a file as bytes, with its entry
    writer.Add(source.AllFiles[0x01000002], source.GetReaderForFile(0x01000002).Buffer);

    // a file as an object
    writer.Add(new DatFile { ObjectId = gfxObj.Id, Iteration = 1 }, gfxObj);
}
```

- A file that is read and packed gives the bytes it was read from: every file of the four retail
  dats does.
- `Pack` takes a count from its collection. It does not write the members that `Unpack` computes
  (`SetupModel.HasPhysicsBSP`, `CombatManeuverTable.Stances`, `GeneratorTable.PlayDayItems` and the
  like): change the data they come from.
- A new object packs once its strings and arrays are set. A null one throws.
- `DatDatabaseWriter` writes a whole new dat. The header gives it the block size, the data set and
  the versions; each `DatFile` gives the id, the flags, the date and the iteration. It does not
  change a dat in place, and it does not compress.

## Changing the library

- Every value a file holds is a public `{ get; set; }` property, read in `Unpack` and written in
  `Pack` in the file's order. `DataClassMemberTests` holds every data class to that.
- A new file type is a class from `FileType` with `[DatFileType]`, and its ids go into
  `DatFile.GetFileType`.
- Public members are not renamed or removed. Mods and other projects use them.
- `dotnet test Source/ACE.DatLoader.Tests` needs no dat files, but for the six tests of `DatTests`.
  Those read the dats from `C:\Turbine\Asheron's Call\` and are inconclusive without them.
