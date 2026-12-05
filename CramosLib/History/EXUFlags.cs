using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public partial class EXU
    {
        
        
        /// <summary>
        /// Last message in the packet from the venue for this instrument
        /// </summary>
        public const byte Last = 1 << 7;

        /// <summary>
        /// Top of book message (not an individual order)
        /// </summary>
        public const byte Tob = 1 << 6;

        /// <summary>
        /// Snapshot, not an incremental update
        /// </summary>
        public const byte Snapshot = 1 << 5;

        /// <summary>
        /// MBP message (Market by Price)
        /// </summary>
        public const byte Mbp = 1 << 4;

        /// <summary>
        /// Possibly inaccurate receive timestamp (clock issues)
        /// </summary>
        public const byte BadTsRecv = 1 << 3;

        /// <summary>
        /// Book may be inaccurate (recovery in progress)
        /// </summary>
        public const byte MaybeBadBook = 1 << 2;

        /// <summary>
        /// Publisher-specific flag
        /// </summary>
        public const byte PublisherSpecific = 1 << 1;

        public bool IsEmpty() => flags == 0;
        public bool IsLast() => (flags & Last) != 0;
        public void SetLast(bool value) { if (value) flags |= Last; else flags &= unchecked((byte)~Last); }
        public bool IsTob() => (flags & Tob) != 0;
        public void SetTob(bool value) { if (value) flags |= Tob; else flags &= unchecked((byte)~Tob); }

        public bool IsSnapshot() => (flags & Snapshot) != 0;
        public void SetSnapshot(bool value) { if (value) flags |= Snapshot; else flags &= unchecked((byte)~Snapshot); }

        public bool IsMbp() => (flags & Mbp) != 0;
        public void SetMbp(bool value) { if (value) flags |= Mbp; else flags &= unchecked((byte)~Mbp); }

        public bool IsBadTsRecv() => (flags & BadTsRecv) != 0;
        public void SetBadTsRecv(bool value) { if (value) flags |= BadTsRecv; else flags &= unchecked((byte)~BadTsRecv); }

        public bool IsMaybeBadBook() => (flags & MaybeBadBook) != 0;
        public void SetMaybeBadBook(bool value) { if (value) flags |= MaybeBadBook; else flags &= unchecked((byte)~MaybeBadBook); }

        public bool IsPublisherSpecific() => (flags & PublisherSpecific) != 0;
        public void SetPublisherSpecific(bool value) { if (value) flags |= PublisherSpecific; else flags &= unchecked((byte)~PublisherSpecific); }

        public void Clear() => flags = 0;
        public ushort Raw() => flags;
        public void SetRaw(byte value) => flags = value;
        public bool Any() => flags != 0;

        public  string FlagsToString()
        {
            var flags = new List<string>();
            if (IsLast()) flags.Add("Last");
            if (IsTob()) flags.Add("Tob");
            if (IsSnapshot()) flags.Add("Snapshot");
            if (IsMbp()) flags.Add("Mbp");
            if (IsBadTsRecv()) flags.Add("BadTsRecv");
            if (IsMaybeBadBook()) flags.Add("MaybeBadBook");
            if (IsPublisherSpecific()) flags.Add("PublisherSpecific");
            return flags.Count > 0 ? string.Join("|", flags) : "None";
        }
    }
}
