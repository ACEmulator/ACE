using System;
using System.Collections.Generic;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The cells that something touches.<para />
    /// Looking for the cells again does not empty the set: it grows until it is cleared. A transition clears its set when it is done,
    /// so its set holds every cell touched along the path. The cells are walked in the order of the dictionary, which the results depend on.
    /// </summary>
    public sealed class CellArray
    {
        public bool AddedOutside;

        public bool LoadCells;

        /// <summary>
        /// A cell that is not loaded is in the set as null.
        /// </summary>
        public readonly Dictionary<uint, ObjCell> Cells = new Dictionary<uint, ObjCell>();

        public void SetStatic()
        {
            AddedOutside = false;
            LoadCells = false;
        }

        public void SetDynamic()
        {
            AddedOutside = false;
            LoadCells = true;
        }

        public void AddCell(uint cellId, ObjCell cell)
        {
            Cells.TryAdd(cellId, cell);
        }

        /// <summary>
        /// By position, for the loops that add cells while they walk the set.
        /// </summary>
        public ObjCell GetCellAt(int index)
        {
            foreach (var cell in Cells.Values)
            {
                if (index == 0)
                    return cell;

                index--;
            }

            throw new ArgumentOutOfRangeException(nameof(index));
        }

        public void RemoveCell(ObjCell cell)
        {
            Cells.Remove(cell.Id);
        }

        public void Reset()
        {
            AddedOutside = false;
            LoadCells = false;
            Cells.Clear();
        }
    }
}
