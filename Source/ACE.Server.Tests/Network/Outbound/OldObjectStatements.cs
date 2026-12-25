using System;
using System.IO;
using System.Reflection;

using ACE.Entity.Enum;
using ACE.Server.Managers;
using ACE.Server.Network;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

namespace ACE.Server.Tests.Network.Outbound
{
    /// <summary>
    /// The statements that WorldObject wrote itself with before it described itself by the definitions in ACE.Networking.
    /// </summary>
    public static class OldObjectStatements
    {
        public static void WriteCreateObject(BinaryWriter writer, WorldObject wo, bool gamedataonly = false, bool adminvision = false, bool changenodraw = false)
        {
            writer.WriteGuid(wo.Guid);

            if (!gamedataonly)
            {
                WriteAppearance(writer, wo);
                WritePhysics(writer, wo, adminvision, changenodraw);
            }

            var weenieFlags = Call<WeenieHeaderFlag>(wo, "CalculateWeenieHeaderFlag");
            var weenieFlags2 = Call<WeenieHeaderFlag2>(wo, "CalculateWeenieHeaderFlag2");

            Call<object>(wo, "UpdateObjectDescriptionFlags");

            var objDescriptionFlags = wo.ObjectDescriptionFlags;

            if (adminvision)
                objDescriptionFlags &= ~ObjectDescriptionFlag.UiHidden;

            writer.Write((uint)weenieFlags);
            writer.WriteString16L(wo.Name ?? string.Empty);
            writer.WritePackedDword(wo.WeenieClassId);
            WritePackedDataId(writer, wo.IconId, 0x6000000);
            writer.Write((uint)wo.ItemType);
            writer.Write((uint)objDescriptionFlags);
            writer.Align();

            if ((objDescriptionFlags & ObjectDescriptionFlag.IncludesSecondHeader) != 0)
                writer.Write((uint)weenieFlags2);

            if ((weenieFlags & WeenieHeaderFlag.PluralName) != 0)
                writer.WriteString16L(wo.PluralName);

            if ((weenieFlags & WeenieHeaderFlag.ItemsCapacity) != 0)
                writer.Write(wo.ItemCapacity ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.ContainersCapacity) != 0)
                writer.Write(wo.ContainerCapacity ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.AmmoType) != 0)
                writer.Write((ushort?)wo.AmmoType ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.Value) != 0)
                writer.Write(wo.Value ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.Usable) != 0)
                writer.Write((uint?)wo.ItemUseable ?? 0u);

            if ((weenieFlags & WeenieHeaderFlag.UseRadius) != 0)
                writer.Write(wo.UseRadius ?? 0u);

            if ((weenieFlags & WeenieHeaderFlag.TargetType) != 0)
                writer.Write((uint?)wo.TargetType ?? 0u);

            if ((weenieFlags & WeenieHeaderFlag.UiEffects) != 0)
                writer.Write((uint?)wo.UiEffects ?? 0u);

            if ((weenieFlags & WeenieHeaderFlag.CombatUse) != 0)
                writer.Write((sbyte?)wo.CombatUse ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.Structure) != 0)
                writer.Write(wo.Structure ?? (ushort)0);

            if ((weenieFlags & WeenieHeaderFlag.MaxStructure) != 0)
                writer.Write(wo.MaxStructure ?? (ushort)0);

            if ((weenieFlags & WeenieHeaderFlag.StackSize) != 0)
                writer.Write((ushort?)wo.StackSize ?? (ushort)0);

            if ((weenieFlags & WeenieHeaderFlag.MaxStackSize) != 0)
                writer.Write(wo.MaxStackSize ?? (ushort)0);

            if ((weenieFlags & WeenieHeaderFlag.Container) != 0)
                writer.Write(wo.ContainerId ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.Wielder) != 0)
                writer.Write(wo.WielderId ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.ValidLocations) != 0)
                writer.Write((uint?)wo.ValidLocations ?? 0u);

            if ((weenieFlags & WeenieHeaderFlag.CurrentlyWieldedLocation) != 0)
                writer.Write((uint?)wo.CurrentWieldedLocation ?? 0u);

            if ((weenieFlags & WeenieHeaderFlag.Priority) != 0)
                writer.Write((uint?)wo.ClothingPriority ?? 0u);

            if ((weenieFlags & WeenieHeaderFlag.RadarBlipColor) != 0)
                writer.Write((byte?)wo.RadarColor ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.RadarBehavior) != 0)
                writer.Write((byte?)wo.RadarBehavior ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.PScript) != 0)
                writer.Write(wo.Script ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.Workmanship) != 0)
                writer.Write(wo.Workmanship ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.Burden) != 0)
                writer.Write((ushort)(wo.EncumbranceVal ?? 0));

            if ((weenieFlags & WeenieHeaderFlag.Spell) != 0)
                writer.Write((ushort?)wo.SpellDID ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.HouseOwner) != 0)
            {

                var houseOwner = wo.HouseOwner;
                var house = wo as House;
                if (house != null && house.HouseType == HouseType.Mansion)
                    houseOwner = house.LinkedHouses[0].HouseOwner;

                writer.Write(houseOwner ?? 0);
            }

            if ((weenieFlags & WeenieHeaderFlag.HouseRestrictions) != 0)
            {
                var house = wo as House;

                if (house.HouseType != HouseType.Apartment && house.CurrentLandblock.IsDungeon)
                {
                    house = house.RootHouse;
                }
                else
                {

                    if (house.HouseType == HouseType.Villa || house.HouseType == HouseType.Mansion)
                        house = house.RootHouse;
                }

                writer.Write(new RestrictionDB(house));
            }

            if ((weenieFlags & WeenieHeaderFlag.HookItemTypes) != 0)
                writer.Write((uint?)wo.HookItemType ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.Monarch) != 0)
                writer.Write(wo.MonarchId ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.HookType) != 0)
                writer.Write(wo.HookType ?? 0);

            if ((weenieFlags & WeenieHeaderFlag.IconOverlay) != 0)
                WritePackedDataId(writer, (wo.IconOverlayId ?? 0), 0x6000000);

            if ((weenieFlags2 & WeenieHeaderFlag2.IconUnderlay) != 0)
                WritePackedDataId(writer, (wo.IconUnderlayId ?? 0), 0x6000000);

            if ((weenieFlags & WeenieHeaderFlag.MaterialType) != 0)
                writer.Write((uint)(wo.MaterialType ?? 0u));

            if ((weenieFlags2 & WeenieHeaderFlag2.Cooldown) != 0)
                writer.Write(wo.CooldownId ?? 0);

            if ((weenieFlags2 & WeenieHeaderFlag2.CooldownDuration) != 0)
                writer.Write((double?)wo.CooldownDuration ?? 0u);

            if ((weenieFlags2 & WeenieHeaderFlag2.PetOwner) != 0)
                writer.Write(wo.PetOwner ?? 0);

            writer.Align();

        }

        public static void WriteAppearance(BinaryWriter writer, WorldObject wo)
        {
            var objDesc = wo.CalculateObjDesc();

            writer.Write((byte)0x11);
            writer.Write((byte)objDesc.SubPalettes.Count);
            writer.Write((byte)objDesc.TextureChanges.Count);
            writer.Write((byte)objDesc.AnimPartChanges.Count);

            if (objDesc.SubPalettes.Count > 0)
                WritePackedDataId(writer, objDesc.PaletteID, 0x4000000);

            foreach (var palette in objDesc.SubPalettes)
            {
                WritePackedDataId(writer, palette.SubPaletteId, 0x4000000);
                writer.Write((byte)palette.Offset);
                writer.Write((byte)palette.Length);
            }

            foreach (var texture in objDesc.TextureChanges)
            {
                writer.Write(texture.PartIndex);
                WritePackedDataId(writer, texture.OldTexture, 0x5000000);
                WritePackedDataId(writer, texture.NewTexture, 0x5000000);
            }

            foreach (var model in objDesc.AnimPartChanges)
            {
                writer.Write(model.Index);
                WritePackedDataId(writer, model.AnimationId, 0x1000000);
            }

            writer.Align();

        }

        private static void WritePhysics(BinaryWriter writer, WorldObject wo, bool adminvision, bool changenodraw)
        {
            var physicsDescriptionFlag = Call<PhysicsDescriptionFlag>(wo, "CalculatedPhysicsDescriptionFlag");

            if (adminvision && wo is Player && wo.CloakStatus == CloakStatus.On)
            {
                physicsDescriptionFlag |= PhysicsDescriptionFlag.Translucency;
            }

            writer.Write((uint)physicsDescriptionFlag);

            var physicsState = Call<PhysicsState>(wo, "GetPhysicsStateOrDefault");

            if (changenodraw)
            {
                physicsState &= ~PhysicsState.NoDraw;
                physicsState &= ~PhysicsState.Cloaked;
            }

            if (wo is SpellProjectile && PropertyManager.GetBool("spell_projectile_ethereal").Item)
                physicsState |= PhysicsState.Ethereal;

            writer.Write((uint)physicsState);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Movement) != 0)
            {
                var movementData = new MovementData(wo, wo.CurrentMotionState);

                var preWritePosition = writer.BaseStream.Position;
                writer.Write((uint)0);

                writer.Write(movementData, false);

                var postWritePosition = writer.BaseStream.Position;

                if (preWritePosition + 4 != postWritePosition)
                {

                    writer.BaseStream.Position = preWritePosition;
                    writer.Write((uint)(postWritePosition - preWritePosition - 4));

                    writer.BaseStream.Position = postWritePosition;
                    writer.Write(Convert.ToUInt32(wo.CurrentMotionState.IsAutonomous));
                }
            }
            else if ((physicsDescriptionFlag & PhysicsDescriptionFlag.AnimationFrame) != 0)
                writer.Write(((uint)(wo.Placement ?? ACE.Entity.Enum.Placement.Default)));

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Position) != 0)
                wo.Location.Serialize(writer);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.MTable) != 0)
                writer.Write(wo.MotionTableId);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.STable) != 0)
                writer.Write(wo.SoundTableId);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.PeTable) != 0)
                writer.Write(wo.PhysicsTableId);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.CSetup) != 0)
                writer.Write(wo.SetupTableId);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Parent) != 0)
            {
                writer.Write(wo.WielderId ?? 0);
                writer.Write((uint)(wo.ParentLocation ?? 0));
            }

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Children) != 0)
            {
                writer.Write(wo.Children.Count);
                foreach (var child in wo.Children)
                {
                    writer.Write(child.Guid);
                    writer.Write(child.LocationId);
                }
            }

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.ObjScale) != 0)
                writer.Write(wo.ObjScale ?? 0f);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Friction) != 0)
                writer.Write(wo.Friction ?? 0f);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Elasticity) != 0)
                writer.Write(wo.Elasticity ?? 0f);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Translucency) != 0)
                if (adminvision && wo is Player && wo.CloakStatus == CloakStatus.On)
                    writer.Write(0.5f);
                else
                    writer.Write(wo.Translucency ?? 0f);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Velocity) != 0)
            {
                writer.Write(wo.Velocity);
            }

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Acceleration) != 0)
            {
                writer.Write(wo.Acceleration);
            }

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.Omega) != 0)
            {
                writer.Write(wo.Omega);
            }

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.DefaultScript) != 0)
                writer.Write(wo.DefaultScriptId ?? 0);

            if ((physicsDescriptionFlag & PhysicsDescriptionFlag.DefaultScriptIntensity) != 0)
                writer.Write(wo.DefaultScriptIntensity ?? 0f);

            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectPosition));
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectMovement));
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectState));
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectVector));
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectTeleport));
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectServerControl));
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectForcePosition));
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectVisualDesc));
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));

            writer.Align();

        }

        /// <summary>
        /// As WritePackedDwordOfKnownType, but an id of 0x4000 to 0x7FFF has four bytes, as in retail. The client reads both forms alike.
        /// </summary>
        private static void WritePackedDataId(BinaryWriter writer, uint value, uint type)
        {
            var id = (value & type) > 0 ? value - type : value;

            if (id >= 0x4000 && id <= 0x7FFF)
            {
                writer.Write((ushort)0x8000);
                writer.Write((ushort)id);
            }
            else
                writer.WritePackedDwordOfKnownType(value, type);
        }

        private static T Call<T>(WorldObject wo, string method)
        {
            return (T)typeof(WorldObject).GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(wo, null);
        }
    }
}
