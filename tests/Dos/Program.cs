using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using PGEdit.Avalonia.Services;
using PGEdit.Avalonia.Models;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidDataException(message);
}
static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
static UnitDto Raw(byte[] image, int index)
{
    var b = image.AsSpan(52 + index * 50, 50);
    int end = b[..20].IndexOf((byte)0);
    Check(end >= 0 && b[..end].ToArray().All(x => x < 128), "Expected NUL-terminated ASCII name");
    return new UnitDto
    {
        Index = index,
        Name = Encoding.ASCII.GetString(b[..end]),
        Type = (UnitType)b[20],
        SoftAttack = b[21],
        HardAttack = b[22],
        AirAttack = b[23],
        NavalAttack = b[24],
        GroundDefense = b[25],
        AirDefense = b[26],
        CloseDefense = b[27],
        LevelPression = b[29],
        Unknown1 = b[30],
        Initiative = b[31],
        Range = b[32],
        Spotting = b[33],
        IsGroundUnit = b[34] == 0,
        MoveType = (MoveType)b[35],
        Movement = b[36],
        Fuel = b[37],
        Ammunition = b[38],
        InitForce = b[39],
        Cost = b[41] * 12,
        LittleIcon = b[42],
        Unknown4 = b[43],
        Unknown5 = b[45]
    };
}
static void Reject<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception("Expected " + typeof(T).Name);
}
if (args.Length is not (0 or 2))
    throw new ArgumentException("Supply both reference files in floppy, CD order or omit both for synthetic tests.");
bool real = args.Length == 2;
Console.WriteLine(real ? "DOS 1.2 reference files" : "Synthetic DOS layout only");
byte[][] inputs = real ? args.Select(File.ReadAllBytes).ToArray() : [Samples.Generate(false), Samples.Generate(true)];
for (int sample = 0; sample < inputs.Length; sample++)
{
    byte[] src = inputs[sample];
    if (real) Check(Hash(src) == Samples.Hashes[sample], "Unexpected reference file or wrong order");
    string label = sample == 0 ? "Floppy" : "CD";
    Console.WriteLine($"{label} bytes={src.Length} SHA256={Hash(src)}");
    Check(src.Length == 21252 && BinaryPrimitives.ReadUInt16LittleEndian(src) == 425 &&
        src.AsSpan(2, 9).SequenceEqual("RESERVED\0"u8), "Not a 425-record DOS sample");
    var expected = Enumerable.Range(0, 424).Select(i => Raw(src, i)).ToArray();
    var dir = Directory.CreateTempSubdirectory("PG-DOS-");
    try
    {
        string path = Path.Combine(dir.FullName, "PANZEQUP.EQP");
        File.WriteAllBytes(path, src);
        void Verify(byte[] bytes, string label) => Check(File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes), label);
        var service = new EquipmentFileService();
        foreach (int cp in new[] { 950, 1252, 850, 437 })
            Check(service.Open(path, cp).SequenceEqual(expected), "Read mismatch CP" + cp);
        Console.WriteLine("PASS raw fields and ASCII names x424 at CP950, 1252, 850, 437");
        var backup = new BackupService();
        string bak = backup.CreateIfFirstTime(path)!;
        Check(backup.CreateIfFirstTime(path) == null && File.ReadAllBytes(bak).SequenceEqual(src), "Backup");
        int[] fields = { 21, 22, 23, 24, 25, 26, 27, 29, 31, 32, 33, 36, 37, 38, 39, 41 };
        foreach (var u in expected)
        {
            int i = u.Index;
            service.WriteBack(u);
            Verify(src, "Unchanged save " + i);
            var edit = u with
            {
                SoftAttack = u.SoftAttack ^ 1,
                HardAttack = u.HardAttack ^ 1,
                AirAttack = u.AirAttack ^ 1,
                NavalAttack = u.NavalAttack ^ 1,
                GroundDefense = u.GroundDefense ^ 1,
                AirDefense = u.AirDefense ^ 1,
                CloseDefense = u.CloseDefense ^ 1,
                LevelPression = u.LevelPression ^ 1,
                Initiative = u.Initiative ^ 1,
                Range = u.Range ^ 1,
                Spotting = u.Spotting ^ 1,
                Movement = u.Movement ^ 1,
                Fuel = u.Fuel ^ 1,
                Ammunition = u.Ammunition ^ 1,
                InitForce = u.InitForce ^ 1,
                Cost = ((u.Cost / 12) ^ 1) * 12
            };
            byte[] changed = (byte[])src.Clone();
            foreach (int offset in fields) changed[52 + i * 50 + offset] ^= 1;
            service.WriteBack(edit);
            Verify(changed, "Unexpected byte change " + i);
            Check(new EquipmentFileService().Open(path, 437)[i] == edit, "Reopen " + i);
            service.WriteBack(u);
            Verify(src, "Restore " + i);
        }
        Console.WriteLine("PASS backup, unchanged save, 16 numeric fields per unit, reopen and full restore x424");
        var batch = expected.Select(u => u with { Fuel = u.Fuel ^ 1 }).ToArray();
        var batchImage = (byte[])src.Clone();
        foreach (var unit in batch) batchImage[52 + 50 * unit.Index + 37] ^= 1;
        Reject<EncoderFallbackException>(() => service.WriteBatch(new[] { batch[0], batch[1] with { Name = "中" } }));
        Verify(src, "Invalid last row changed the first");
        File.WriteAllBytes(path, batchImage);
        Reject<IOException>(() => service.WriteBatch(batch));
        Verify(batchImage, "External change overwritten");
        File.WriteAllBytes(path, src);
        service.WriteBatch(batch);
        Verify(batchImage, "Batch write");
        service.WriteBatch(expected);
        Verify(src, "Batch restore");
        Console.WriteLine("PASS all 424 rows in one batch, restore, invalid last row, external change");
        var first = service.Open(path, 850)[0];
        service.WriteBack(first with { Name = "Città" });
        byte[] renamed = (byte[])src.Clone();
        Array.Clear(renamed, 52, 20);
        new byte[] { 67, 105, 116, 116, 0x85 }.CopyTo(renamed, 52);
        Verify(renamed, "CP850 bytes");
        Check(new EquipmentFileService().Open(path, 850)[0].Name == "Città", "CP850 reopen");
        service.WriteBack(first);
        Reject<EncoderFallbackException>(() => service.WriteBack(first with { Name = new string('a', 20) }));
        Reject<EncoderFallbackException>(() => service.WriteBack(first with { Name = "中" }));
        Verify(src, "Name restore");
        Console.WriteLine("PASS synthetic CP850 rename and restore, rejected 20-byte and unencodable names");
        var badCount = (byte[])src.Clone(); badCount[0] ^= 1;
        var badReserved = (byte[])src.Clone(); badReserved[2] ^= 1;
        foreach (var corrupt in new[] { src[..^1], badCount, badReserved })
        {
            var badPath = Path.Combine(dir.FullName, "bad.eqp");
            File.WriteAllBytes(badPath, corrupt);
            Reject<InvalidDataException>(() => service.Open(badPath, 437));
        }
        if (real) Check(File.ReadAllBytes(args[sample]).SequenceEqual(src), "Input changed");
        Verify(src, "Final byte comparison");
        Console.WriteLine($"PASS truncated, bad count, bad RESERVED rejected. Restored SHA256={Hash(File.ReadAllBytes(path))}");
    }
    finally { dir.Delete(true); }
}
var differences = Enumerable.Range(0, inputs[0].Length)
    .Where(i => inputs[0][i] != inputs[1][i]);
Check(differences.SequenceEqual(new[] { 5346, 6146, 10073, 13696, 13846, 19046, 20096, 20796 }), "Edition differences");
Console.WriteLine("PASS eight expected differences between samples");
UiProbe.Run(inputs);
