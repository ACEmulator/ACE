using System;
using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Server.Network.Structure
{
    public class CMostlyConsecutiveIntSet
    {
        public int Iterations;
        public List<int> Ints = new();

        public CMostlyConsecutiveIntSet() { }

        public CMostlyConsecutiveIntSet(in DatIterationList list)
        {
            Iterations = list.Count;
            Ints.AddRange(list.Set);
        }

        public override string ToString()
        {
            var str = "";

            str += $"Iterations:  {Iterations}" + Environment.NewLine;
            str += "Ints:" + Environment.NewLine;

            foreach (var i in Ints)
                str += $"  |   {i}" + Environment.NewLine;

            return str;
        }
    }
}
