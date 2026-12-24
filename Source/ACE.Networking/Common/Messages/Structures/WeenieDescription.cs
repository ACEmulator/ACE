using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// What an object is, as far as every client that knows of it is told: its name, its kind, its icon and what can be done with it.<para />
    /// The name, the class, the icon, the type and the flags are always sent. Of the others, a value that is null is not sent,
    /// and the flags that tell the client which values follow are made from which of them are set.<para />
    /// retail: PublicWeenieDesc::Pack, PublicWeenieDesc::UnPack
    /// </summary>
    public readonly record struct WeenieDescription : IMessageStructure<WeenieDescription>
    {
        // Icons are sent as their place among the dat files' icons
        private const uint IconFirstId = 0x06000000;

        /// <summary>
        /// The flags, an empty name, the class, the icon, the type and the object's flags, with the padding after them.
        /// </summary>
        public static int MinSize => 20;

        public string Name { get; init; }

        /// <summary>
        /// The class of weenie that the object was made from.
        /// </summary>
        public uint ClassId { get; init; }

        public uint IconId { get; init; }

        public ItemType Type { get; init; }

        /// <summary>
        /// What the object is and does. <see cref="ObjectDescriptionFlag.IncludesSecondHeader"/> is also set when it is written
        /// if one of the four values that need it is.
        /// </summary>
        public ObjectDescriptionFlag ObjectFlags { get; init; }

        public string PluralName { get; init; }

        /// <summary>
        /// How many things it holds.
        /// </summary>
        public byte? ItemsCapacity { get; init; }

        /// <summary>
        /// How many packs it holds.
        /// </summary>
        public byte? ContainersCapacity { get; init; }

        public AmmoType? AmmoType { get; init; }

        public uint? Value { get; init; }

        public Usable? Usable { get; init; }

        /// <summary>
        /// How near the player has to be to use it, in metres.
        /// </summary>
        public float? UseRadius { get; init; }

        /// <summary>
        /// The kinds of thing that it can be used on.
        /// </summary>
        public ItemType? TargetType { get; init; }

        public UiEffects? UiEffects { get; init; }

        public CombatUse? CombatUse { get; init; }

        /// <summary>
        /// The uses that it has left.
        /// </summary>
        public ushort? Structure { get; init; }

        public ushort? MaxStructure { get; init; }

        public ushort? StackSize { get; init; }

        public ushort? MaxStackSize { get; init; }

        /// <summary>
        /// The pack or the character that holds it.
        /// </summary>
        public uint? ContainerId { get; init; }

        /// <summary>
        /// The character that wears or wields it.
        /// </summary>
        public uint? WielderId { get; init; }

        /// <summary>
        /// Where it can be worn or wielded.
        /// </summary>
        public EquipMask? ValidLocations { get; init; }

        /// <summary>
        /// Where it is worn or wielded.
        /// </summary>
        public EquipMask? CurrentLocation { get; init; }

        /// <summary>
        /// The layers of clothing that it takes up.
        /// </summary>
        public CoverageMask? Priority { get; init; }

        public RadarColor? RadarColor { get; init; }

        public RadarBehavior? RadarBehavior { get; init; }

        /// <summary>
        /// The effect that it plays.
        /// </summary>
        public ushort? Script { get; init; }

        public float? Workmanship { get; init; }

        public ushort? Burden { get; init; }

        public ushort? SpellId { get; init; }

        public uint? HouseOwnerId { get; init; }

        /// <summary>
        /// Who may enter the house.
        /// </summary>
        public HouseRestrictions? HouseRestrictions { get; init; }

        /// <summary>
        /// The kinds of thing that the hook takes.
        /// </summary>
        public ItemType? HookItemTypes { get; init; }

        public uint? MonarchId { get; init; }

        /// <summary>
        /// The kinds of hook that it can be put on.
        /// </summary>
        public HookType? HookType { get; init; }

        public uint? IconOverlayId { get; init; }

        public uint? IconUnderlayId { get; init; }

        public MaterialType? Material { get; init; }

        /// <summary>
        /// The group of things that share its cooldown.
        /// </summary>
        public uint? CooldownId { get; init; }

        /// <summary>
        /// In seconds.
        /// </summary>
        public double? CooldownDuration { get; init; }

        public uint? PetOwnerId { get; init; }

        /// <summary>
        /// The writer must be at a multiple of 4 bytes into its message. The order of the values is the client's, and not that of their flags.
        /// </summary>
        public void Write(ref MessageWriter writer)
        {
            var flags = WeenieHeaderFlag.None;
            var flags2 = WeenieHeaderFlag2.None;

            if (PluralName != null)
                flags |= WeenieHeaderFlag.PluralName;

            if (ItemsCapacity != null)
                flags |= WeenieHeaderFlag.ItemsCapacity;

            if (ContainersCapacity != null)
                flags |= WeenieHeaderFlag.ContainersCapacity;

            if (AmmoType != null)
                flags |= WeenieHeaderFlag.AmmoType;

            if (Value != null)
                flags |= WeenieHeaderFlag.Value;

            if (Usable != null)
                flags |= WeenieHeaderFlag.Usable;

            if (UseRadius != null)
                flags |= WeenieHeaderFlag.UseRadius;

            if (TargetType != null)
                flags |= WeenieHeaderFlag.TargetType;

            if (UiEffects != null)
                flags |= WeenieHeaderFlag.UiEffects;

            if (CombatUse != null)
                flags |= WeenieHeaderFlag.CombatUse;

            if (Structure != null)
                flags |= WeenieHeaderFlag.Structure;

            if (MaxStructure != null)
                flags |= WeenieHeaderFlag.MaxStructure;

            if (StackSize != null)
                flags |= WeenieHeaderFlag.StackSize;

            if (MaxStackSize != null)
                flags |= WeenieHeaderFlag.MaxStackSize;

            if (ContainerId != null)
                flags |= WeenieHeaderFlag.Container;

            if (WielderId != null)
                flags |= WeenieHeaderFlag.Wielder;

            if (ValidLocations != null)
                flags |= WeenieHeaderFlag.ValidLocations;

            if (CurrentLocation != null)
                flags |= WeenieHeaderFlag.CurrentlyWieldedLocation;

            if (Priority != null)
                flags |= WeenieHeaderFlag.Priority;

            if (RadarColor != null)
                flags |= WeenieHeaderFlag.RadarBlipColor;

            if (RadarBehavior != null)
                flags |= WeenieHeaderFlag.RadarBehavior;

            if (Script != null)
                flags |= WeenieHeaderFlag.PScript;

            if (Workmanship != null)
                flags |= WeenieHeaderFlag.Workmanship;

            if (Burden != null)
                flags |= WeenieHeaderFlag.Burden;

            if (SpellId != null)
                flags |= WeenieHeaderFlag.Spell;

            if (HouseOwnerId != null)
                flags |= WeenieHeaderFlag.HouseOwner;

            if (HouseRestrictions != null)
                flags |= WeenieHeaderFlag.HouseRestrictions;

            if (HookItemTypes != null)
                flags |= WeenieHeaderFlag.HookItemTypes;

            if (MonarchId != null)
                flags |= WeenieHeaderFlag.Monarch;

            if (HookType != null)
                flags |= WeenieHeaderFlag.HookType;

            if (IconOverlayId != null)
                flags |= WeenieHeaderFlag.IconOverlay;

            if (IconUnderlayId != null)
                flags2 |= WeenieHeaderFlag2.IconUnderlay;

            if (Material != null)
                flags |= WeenieHeaderFlag.MaterialType;

            if (CooldownId != null)
                flags2 |= WeenieHeaderFlag2.Cooldown;

            if (CooldownDuration != null)
                flags2 |= WeenieHeaderFlag2.CooldownDuration;

            if (PetOwnerId != null)
                flags2 |= WeenieHeaderFlag2.PetOwner;

            var objectFlags = ObjectFlags;

            if (flags2 != WeenieHeaderFlag2.None)
                objectFlags |= ObjectDescriptionFlag.IncludesSecondHeader;

            writer.WriteUInt32((uint)flags);
            writer.WriteString16(Name);
            writer.WritePackedClassId(ClassId);
            writer.WritePackedDataId(IconId, IconFirstId);
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32((uint)objectFlags);
            writer.Align();

            if ((objectFlags & ObjectDescriptionFlag.IncludesSecondHeader) != 0)
                writer.WriteUInt32((uint)flags2);

            if (PluralName != null)
                writer.WriteString16(PluralName);

            if (ItemsCapacity != null)
                writer.WriteByte(ItemsCapacity.GetValueOrDefault());

            if (ContainersCapacity != null)
                writer.WriteByte(ContainersCapacity.GetValueOrDefault());

            if (AmmoType != null)
                writer.WriteUInt16((ushort)AmmoType.GetValueOrDefault());

            if (Value != null)
                writer.WriteUInt32(Value.GetValueOrDefault());

            if (Usable != null)
                writer.WriteUInt32((uint)Usable.GetValueOrDefault());

            if (UseRadius != null)
                writer.WriteSingle(UseRadius.GetValueOrDefault());

            if (TargetType != null)
                writer.WriteUInt32((uint)TargetType.GetValueOrDefault());

            if (UiEffects != null)
                writer.WriteUInt32((uint)UiEffects.GetValueOrDefault());

            if (CombatUse != null)
                writer.WriteByte((byte)CombatUse.GetValueOrDefault());

            if (Structure != null)
                writer.WriteUInt16(Structure.GetValueOrDefault());

            if (MaxStructure != null)
                writer.WriteUInt16(MaxStructure.GetValueOrDefault());

            if (StackSize != null)
                writer.WriteUInt16(StackSize.GetValueOrDefault());

            if (MaxStackSize != null)
                writer.WriteUInt16(MaxStackSize.GetValueOrDefault());

            if (ContainerId != null)
                writer.WriteUInt32(ContainerId.GetValueOrDefault());

            if (WielderId != null)
                writer.WriteUInt32(WielderId.GetValueOrDefault());

            if (ValidLocations != null)
                writer.WriteUInt32((uint)ValidLocations.GetValueOrDefault());

            if (CurrentLocation != null)
                writer.WriteUInt32((uint)CurrentLocation.GetValueOrDefault());

            if (Priority != null)
                writer.WriteUInt32((uint)Priority.GetValueOrDefault());

            if (RadarColor != null)
                writer.WriteByte((byte)RadarColor.GetValueOrDefault());

            if (RadarBehavior != null)
                writer.WriteByte((byte)RadarBehavior.GetValueOrDefault());

            if (Script != null)
                writer.WriteUInt16(Script.GetValueOrDefault());

            if (Workmanship != null)
                writer.WriteSingle(Workmanship.GetValueOrDefault());

            if (Burden != null)
                writer.WriteUInt16(Burden.GetValueOrDefault());

            if (SpellId != null)
                writer.WriteUInt16(SpellId.GetValueOrDefault());

            if (HouseOwnerId != null)
                writer.WriteUInt32(HouseOwnerId.GetValueOrDefault());

            if (HouseRestrictions != null)
                HouseRestrictions.GetValueOrDefault().Write(ref writer);

            if (HookItemTypes != null)
                writer.WriteUInt32((uint)HookItemTypes.GetValueOrDefault());

            if (MonarchId != null)
                writer.WriteUInt32(MonarchId.GetValueOrDefault());

            if (HookType != null)
                writer.WriteUInt16((ushort)HookType.GetValueOrDefault());

            if (IconOverlayId != null)
                writer.WritePackedDataId(IconOverlayId.GetValueOrDefault(), IconFirstId);

            if (IconUnderlayId != null)
                writer.WritePackedDataId(IconUnderlayId.GetValueOrDefault(), IconFirstId);

            if (Material != null)
                writer.WriteUInt32((uint)Material.GetValueOrDefault());

            if (CooldownId != null)
                writer.WriteUInt32(CooldownId.GetValueOrDefault());

            if (CooldownDuration != null)
                writer.WriteDouble(CooldownDuration.GetValueOrDefault());

            if (PetOwnerId != null)
                writer.WriteUInt32(PetOwnerId.GetValueOrDefault());

            writer.Align();
        }

        /// <summary>
        /// The reader must be at a multiple of 4 bytes into its message.
        /// </summary>
        public static WeenieDescription Read(ref MessageReader reader)
        {
            var flags = (WeenieHeaderFlag)reader.ReadUInt32();
            var name = reader.ReadString16();
            var classId = reader.ReadPackedClassId();
            var iconId = reader.ReadPackedDataId(IconFirstId);
            var type = (ItemType)reader.ReadUInt32();
            var objectFlags = (ObjectDescriptionFlag)reader.ReadUInt32();

            reader.Align();

            var flags2 = (objectFlags & ObjectDescriptionFlag.IncludesSecondHeader) != 0 ? (WeenieHeaderFlag2)reader.ReadUInt32() : WeenieHeaderFlag2.None;

            var pluralName = (flags & WeenieHeaderFlag.PluralName) != 0 ? reader.ReadString16() : null;
            var itemsCapacity = (flags & WeenieHeaderFlag.ItemsCapacity) != 0 ? reader.ReadByte() : (byte?)null;
            var containersCapacity = (flags & WeenieHeaderFlag.ContainersCapacity) != 0 ? reader.ReadByte() : (byte?)null;
            var ammoType = (flags & WeenieHeaderFlag.AmmoType) != 0 ? (AmmoType)reader.ReadUInt16() : (AmmoType?)null;
            var value = (flags & WeenieHeaderFlag.Value) != 0 ? reader.ReadUInt32() : (uint?)null;
            var usable = (flags & WeenieHeaderFlag.Usable) != 0 ? (Usable)reader.ReadUInt32() : (Usable?)null;
            var useRadius = (flags & WeenieHeaderFlag.UseRadius) != 0 ? reader.ReadSingle() : (float?)null;
            var targetType = (flags & WeenieHeaderFlag.TargetType) != 0 ? (ItemType)reader.ReadUInt32() : (ItemType?)null;
            var uiEffects = (flags & WeenieHeaderFlag.UiEffects) != 0 ? (UiEffects)reader.ReadUInt32() : (UiEffects?)null;
            var combatUse = (flags & WeenieHeaderFlag.CombatUse) != 0 ? (CombatUse)reader.ReadByte() : (CombatUse?)null;
            var structure = (flags & WeenieHeaderFlag.Structure) != 0 ? reader.ReadUInt16() : (ushort?)null;
            var maxStructure = (flags & WeenieHeaderFlag.MaxStructure) != 0 ? reader.ReadUInt16() : (ushort?)null;
            var stackSize = (flags & WeenieHeaderFlag.StackSize) != 0 ? reader.ReadUInt16() : (ushort?)null;
            var maxStackSize = (flags & WeenieHeaderFlag.MaxStackSize) != 0 ? reader.ReadUInt16() : (ushort?)null;
            var containerId = (flags & WeenieHeaderFlag.Container) != 0 ? reader.ReadUInt32() : (uint?)null;
            var wielderId = (flags & WeenieHeaderFlag.Wielder) != 0 ? reader.ReadUInt32() : (uint?)null;
            var validLocations = (flags & WeenieHeaderFlag.ValidLocations) != 0 ? (EquipMask)reader.ReadUInt32() : (EquipMask?)null;
            var currentLocation = (flags & WeenieHeaderFlag.CurrentlyWieldedLocation) != 0 ? (EquipMask)reader.ReadUInt32() : (EquipMask?)null;
            var priority = (flags & WeenieHeaderFlag.Priority) != 0 ? (CoverageMask)reader.ReadUInt32() : (CoverageMask?)null;
            var radarColor = (flags & WeenieHeaderFlag.RadarBlipColor) != 0 ? (RadarColor)reader.ReadByte() : (RadarColor?)null;
            var radarBehavior = (flags & WeenieHeaderFlag.RadarBehavior) != 0 ? (RadarBehavior)reader.ReadByte() : (RadarBehavior?)null;
            var script = (flags & WeenieHeaderFlag.PScript) != 0 ? reader.ReadUInt16() : (ushort?)null;
            var workmanship = (flags & WeenieHeaderFlag.Workmanship) != 0 ? reader.ReadSingle() : (float?)null;
            var burden = (flags & WeenieHeaderFlag.Burden) != 0 ? reader.ReadUInt16() : (ushort?)null;
            var spellId = (flags & WeenieHeaderFlag.Spell) != 0 ? reader.ReadUInt16() : (ushort?)null;
            var houseOwnerId = (flags & WeenieHeaderFlag.HouseOwner) != 0 ? reader.ReadUInt32() : (uint?)null;
            var houseRestrictions = (flags & WeenieHeaderFlag.HouseRestrictions) != 0 ? Structures.HouseRestrictions.Read(ref reader) : default(HouseRestrictions?);
            var hookItemTypes = (flags & WeenieHeaderFlag.HookItemTypes) != 0 ? (ItemType)reader.ReadUInt32() : (ItemType?)null;
            var monarchId = (flags & WeenieHeaderFlag.Monarch) != 0 ? reader.ReadUInt32() : (uint?)null;
            var hookType = (flags & WeenieHeaderFlag.HookType) != 0 ? (HookType)reader.ReadUInt16() : (HookType?)null;
            var iconOverlayId = (flags & WeenieHeaderFlag.IconOverlay) != 0 ? reader.ReadPackedDataId(IconFirstId) : (uint?)null;
            var iconUnderlayId = (flags2 & WeenieHeaderFlag2.IconUnderlay) != 0 ? reader.ReadPackedDataId(IconFirstId) : (uint?)null;
            var material = (flags & WeenieHeaderFlag.MaterialType) != 0 ? (MaterialType)reader.ReadUInt32() : (MaterialType?)null;
            var cooldownId = (flags2 & WeenieHeaderFlag2.Cooldown) != 0 ? reader.ReadUInt32() : (uint?)null;
            var cooldownDuration = (flags2 & WeenieHeaderFlag2.CooldownDuration) != 0 ? reader.ReadDouble() : (double?)null;
            var petOwnerId = (flags2 & WeenieHeaderFlag2.PetOwner) != 0 ? reader.ReadUInt32() : (uint?)null;

            reader.Align();

            return new WeenieDescription
            {
                Name = name,
                ClassId = classId,
                IconId = iconId,
                Type = type,
                ObjectFlags = objectFlags,
                PluralName = pluralName,
                ItemsCapacity = itemsCapacity,
                ContainersCapacity = containersCapacity,
                AmmoType = ammoType,
                Value = value,
                Usable = usable,
                UseRadius = useRadius,
                TargetType = targetType,
                UiEffects = uiEffects,
                CombatUse = combatUse,
                Structure = structure,
                MaxStructure = maxStructure,
                StackSize = stackSize,
                MaxStackSize = maxStackSize,
                ContainerId = containerId,
                WielderId = wielderId,
                ValidLocations = validLocations,
                CurrentLocation = currentLocation,
                Priority = priority,
                RadarColor = radarColor,
                RadarBehavior = radarBehavior,
                Script = script,
                Workmanship = workmanship,
                Burden = burden,
                SpellId = spellId,
                HouseOwnerId = houseOwnerId,
                HouseRestrictions = houseRestrictions,
                HookItemTypes = hookItemTypes,
                MonarchId = monarchId,
                HookType = hookType,
                IconOverlayId = iconOverlayId,
                IconUnderlayId = iconUnderlayId,
                Material = material,
                CooldownId = cooldownId,
                CooldownDuration = cooldownDuration,
                PetOwnerId = petOwnerId,
            };
        }
    }
}
