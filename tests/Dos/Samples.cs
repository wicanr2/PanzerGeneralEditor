using System.Buffers.Binary;
using System.Text;

static class Samples
{
    public static readonly string[] Hashes = {
        "139ff355d8c709a05a1b5401cdc93136b5e58c388fb450879d545285c437d645",
        "6242a546ca9d3cadb85e67c66801eb6e9cf10f89f8a415faf76ee77d23c52a52"
    };

    // Invented data with nonzero opaque bytes. Only the Archer probe and
    // the differing offsets mirror the pair of reference files.
    public static byte[] Generate(bool cd)
    {
        var bytes = new byte[2 + 425 * 50];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, 425);
        "RESERVED"u8.CopyTo(bytes.AsSpan(2));
        for (int record = 1; record <= 424; record++)
        {
            var row = bytes.AsSpan(2 + record * 50, 50);
            Encoding.ASCII.GetBytes(record == 201 ? "GB Archer" : $"Test {record}", row);
            for (int j = 20; j < 50; j++)
                row[j] = (byte)((record + 7 * j) % 16);
            row[34] %= 2;
            row[35] %= 8;
            if (record == 201) row[21] = (byte)(cd ? 0 : 1);
            if (cd && record is 106 or 122 or 273 or 276 or 380 or 401 or 415)
                row[44] ^= 0x80;
        }
        return bytes;
    }
}
