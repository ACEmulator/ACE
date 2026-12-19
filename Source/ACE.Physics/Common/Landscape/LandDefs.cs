using System;
using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The numbering of the land: 255 by 255 landblocks, each 8 by 8 outdoor cells of 24 m.<para />
    /// A cell id holds the landblock's column and row in its two high bytes and the cell in its low 16 bits:
    /// 1 to 64 outdoors (column times 8, plus row, plus 1), and from 0x100 for a cell inside a building or a dungeon.
    /// A land coordinate counts outdoor cells across the whole map.
    /// </summary>
    public static class LandDefs
    {
        public const int BlockCellID = 0x0000FFFF;
        public const int FirstEnvCellID = 0x100;
        public const int LastEnvCellID = 0xFFFD;
        public const int FirstLandCellID = 1;
        public const int LastLandCellID = 64;

        public const uint BlockMask = 0xFFFF0000;
        public const int BlockX_Mask = 0xFF00;
        public const int BlockY_Mask = 0x00FF;
        public const int CellID_Mask = 0x0000FFFF;
        public const int LandblockMask = 7;

        public const int BlockPartShift = 16;
        public const int LandblockShift = 3;
        public const int MaxBlockShift = 8;

        public const int BlockLength = 192;
        public const int CellLength = 24;
        public const int LandLength = 2040;
        public const int VertexDim = 9;
        public const int BlockSide = 8;
        public const int VertexPerCell = 1;
        public const int HalfSquareLength = 12;
        public const int SquareLength = 24;

        /// <summary>
        /// Gives a position that has left its landblock's square the outdoor cell and landblock it is over, and its origin there.
        /// </summary>
        /// <returns>False, with the cell set to 0, when the place is off the map.</returns>
        public static bool AdjustToOutside(ref WorldPosition pos)
        {
            return AdjustToOutside(ref pos.Cell, ref pos.Frame.Origin);
        }

        public static bool AdjustToOutside(ref uint blockCellID, ref Vector3 loc)
        {
            var cellID = (uint)(blockCellID & CellID_Mask);

            if (CellInRange(cellID))
            {
                if (Math.Abs(loc.X) < PhysicsGlobals.Epsilon)
                    loc.X = 0;
                if (Math.Abs(loc.Y) < PhysicsGlobals.Epsilon)
                    loc.Y = 0;

                var lcoord = GetOutsideLcoord(blockCellID, loc.X, loc.Y);
                if (lcoord.HasValue)
                {
                    blockCellID = (uint)LcoordToGid(lcoord.Value.X, lcoord.Value.Y);
                    loc.X -= (float)Math.Floor(loc.X / BlockLength) * BlockLength;
                    loc.Y -= (float)Math.Floor(loc.Y / BlockLength) * BlockLength;
                    return true;
                }
            }
            blockCellID = 0;
            return false;
        }

        /// <summary>
        /// Whether a sphere at a point lies wholly within its landblock's square.
        /// </summary>
        public static bool InBlock(Vector3 pos, float radius)
        {
            if (pos.X < radius || pos.Y < radius)
                return false;

            var blockRadius = BlockLength - radius;
            return pos.X < blockRadius && pos.Y < blockRadius;
        }

        /// <summary>
        /// The land coordinate of a landblock's south-west cell.
        /// </summary>
        public static Vector2? BlockIdToLcoord(uint cellID)
        {
            var x = (cellID >> BlockPartShift & BlockX_Mask) >> MaxBlockShift << LandblockShift;
            var y = (cellID >> BlockPartShift & BlockY_Mask) << LandblockShift;

            if (x < 0 || y < 0 || x >= LandLength || y >= LandLength)
                return null;
            else
                return new Vector2(x, y);
        }

        /// <summary>
        /// The land coordinate of an outdoor cell.
        /// </summary>
        /// <param name="envCheck">Whether an indoor cell has none.</param>
        public static Vector2? GidToLcoord(uint cellID, bool envCheck = true)
        {
            if (!InboundValidCellId(cellID))
                return null;

            if (envCheck && (cellID & CellID_Mask) >= FirstEnvCellID)
                return null;

            var x = (cellID >> BlockPartShift & BlockX_Mask) >> MaxBlockShift << LandblockShift;
            var y = (cellID >> BlockPartShift & BlockY_Mask) << LandblockShift;

            x += (cellID & CellID_Mask) - FirstLandCellID >> LandblockShift;
            y += (cellID & CellID_Mask) - FirstLandCellID & LandblockMask;

            if (x < 0 || y < 0 || x >= LandLength || y >= LandLength)
                return null;

            return new Vector2(x, y);
        }

        /// <summary>
        /// The land coordinate of the outdoor cell under a point, which is given against a landblock and may lie outside its square.
        /// </summary>
        public static Vector2? GetOutsideLcoord(uint blockCellID, float _x, float _y)
        {
            var cellID = (uint)(blockCellID & CellID_Mask);

            if (CellInRange(cellID))
            {
                var offset = BlockIdToLcoord(blockCellID);
                if (!offset.HasValue) return null;

                var x = offset.Value.X + (float)Math.Floor(_x / CellLength);
                var y = offset.Value.Y + (float)Math.Floor(_y / CellLength);

                if (x < 0 || y < 0 || x >= LandLength || y >= LandLength)
                    return null;
                else
                    return new Vector2(x, y);
            }
            return null;
        }

        public static bool CellInRange(uint cellID)
        {
            return cellID == BlockCellID ||
                   cellID >= FirstLandCellID && cellID <= LastLandCellID ||
                   cellID >= FirstEnvCellID && cellID <= LastEnvCellID;
        }

        /// <summary>
        /// The id of the outdoor cell at a land coordinate, or 0 off the map.
        /// </summary>
        public static int LcoordToGid(float _x, float _y)
        {
            var x = (int)_x;
            var y = (int)_y;

            if (x < 0 || y < 0 || x >= LandLength || y >= LandLength)
                return 0;

            var block = (x >> LandblockShift << MaxBlockShift) | (y >> LandblockShift);
            var cell = FirstLandCellID + ((x & LandblockMask) << LandblockShift) + (y & LandblockMask);

            return block << BlockPartShift | cell;
        }

        public static bool InboundValidCellId(uint blockCellID)
        {
            var cellID = (uint)(blockCellID & CellID_Mask);

            if (CellInRange(cellID))
            {
                var block_x = (blockCellID >> BlockPartShift & BlockX_Mask) >> MaxBlockShift << LandblockShift;
                if (block_x >= 0 && block_x < LandLength)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// How many landblocks apart two cells are, along the axis on which they are further apart.
        /// </summary>
        public static int GetBlockDist(uint cellA, uint cellB)
        {
            var lbxA = cellA >> 24;
            var lbyA = (cellA >> 16) & 0xFF;

            var lbxB = cellB >> 24;
            var lbyB = (cellB >> 16) & 0xFF;

            var dx = (int)Math.Abs((int)lbxA - lbxB);
            var dy = (int)Math.Abs((int)lbyA - lbyB);

            return Math.Max(dx, dy);
        }

        /// <summary>
        /// The outdoor cell of a landblock that an origin within the landblock's square is over.
        /// </summary>
        /// <param name="blockCellID">Any cell of the landblock.</param>
        public static uint GetOutdoorCell(uint blockCellID, Vector3 origin)
        {
            var cellX = (uint)(origin.X / CellLength);
            var cellY = (uint)(origin.Y / CellLength);

            var cellID = (uint)(cellX * BlockSide + cellY + 1);

            return blockCellID & 0xFFFF0000 | cellID;
        }
    }
}
